#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;

namespace RoundBoxGames.SpriteSoftBody2D.Editor.Mcp
{
    /// <summary>Opt-in loopback MCP transport. Merely loading the editor never opens a listener.</summary>
    [InitializeOnLoad]
    internal static class SoftBodyMcpServer
    {
        private const string LoopbackHost = "127.0.0.1";
        private const string EndpointPath = "/mcp/";
        private const string JsonMediaType = "application/json";
        private const string EventStreamMediaType = "text/event-stream";
        private const string ProtocolVersionHeader = "MCP-Protocol-Version";
        private const string BearerPrefix = "Bearer ";
        private const int MinimumTokenCharacters = 32;
        private const int MaximumTokenCharacters = 4096;
        private const int MinimumPort = 1;
        private const int MaximumPort = 65535;
        private const int MaximumBodyBytes = 256 * 1024;
        private const int ReadBufferBytes = 8192;
        private const int MaximumConcurrentRequests = 8;
        private const int MaximumQueuedRequests = 16;
        private const int MaximumPendingDispatches = 16;
        private const int MainThreadExecutionsPerUpdate = 1;
        private const int IoTimeoutMilliseconds = 10000;
        private const int DispatchDeadlineMilliseconds = 30000;
        private const int MillisecondsPerSecond = 1000;
        private const int HashBytes = 32;
        private const string DeadlineMessage = "The Unity Editor was busy; this request expired before execution. No tool was run.";
        private const string StoppedMessage = "The local MCP server stopped before this request began execution.";

        private static readonly int MainThreadId = Thread.CurrentThread.ManagedThreadId;
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
        private static ServerRuntime _runtime;
        private static string _lastError = string.Empty;

        static SoftBodyMcpServer()
        {
            EditorApplication.update += Update;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        /// <summary>True once background binding succeeds, and false while starting or stopping.</summary>
        internal static bool IsRunning => Volatile.Read(ref _runtime)?.IsRunning == true;

        /// <summary>The selected running/starting port, or zero when stopped.</summary>
        internal static int Port => Volatile.Read(ref _runtime)?.Port ?? 0;

        /// <summary>A credential-free startup/listener error suitable for the editor UI.</summary>
        internal static string LastError => Volatile.Read(ref _runtime)?.FailureMessage ?? Volatile.Read(ref _lastError);

        /// <summary>Starts asynchronously from the editor main thread; poll IsRunning and LastError for the outcome.</summary>
        internal static void Start(int port, string token)
        {
            if (Thread.CurrentThread.ManagedThreadId != MainThreadId)
            {
                Volatile.Write(ref _lastError, "Start the MCP server from the Unity Editor main thread.");
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Volatile.Write(ref _lastError, "The MCP server can only be started in Edit Mode.");
                return;
            }
            ServerRuntime previous = Volatile.Read(ref _runtime);
            if (previous != null && !previous.IsStopping)
            {
                Volatile.Write(ref _lastError, "The MCP server is already running or starting. Stop it before starting again.");
                return;
            }
            if (port < MinimumPort || port > MaximumPort)
            {
                Volatile.Write(ref _lastError, "Choose a TCP port between 1 and 65535.");
                return;
            }
            if (!IsValidToken(token))
            {
                Volatile.Write(ref _lastError, "Use a bearer token of 32 to 4096 visible ASCII characters, without spaces.");
                return;
            }

            try
            {
                // Retain only a fixed-size digest, never the bearer token itself.
                var runtime = new ServerRuntime(port, HashToken(token));
                Volatile.Write(ref _lastError, string.Empty);
                Volatile.Write(ref _runtime, runtime);
                runtime.Begin();
            }
            catch (Exception)
            {
                Stop();
                Volatile.Write(ref _lastError, "Unable to create the local MCP listener. Check platform support and listener permissions.");
            }
        }

        /// <summary>Cancels unstarted editor work and closes the listener without waiting for request tasks.</summary>
        internal static void Stop()
        {
            ServerRuntime runtime = Interlocked.Exchange(ref _runtime, null);
            if (runtime == null)
            {
                return;
            }
            if (runtime.FailureMessage != null)
            {
                Volatile.Write(ref _lastError, runtime.FailureMessage);
            }
            runtime.RequestStop();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            Stop();
        }

        private static void Update()
        {
            ServerRuntime runtime = Volatile.Read(ref _runtime);
            if (runtime == null)
            {
                return;
            }
            if (runtime.FailureMessage != null)
            {
                Stop();
                return;
            }
            if (!runtime.IsRunning)
            {
                return;
            }

            int executions = 0;
            for (int inspected = 0; inspected < MaximumPendingDispatches && executions < MainThreadExecutionsPerUpdate; inspected++)
            {
                if (runtime.IsStopping || !runtime.TryDequeueDispatch(out MainThreadWork work, out bool started))
                {
                    break;
                }
                if (!started)
                {
                    continue;
                }

                executions++;
                // A started operation is never deadline-cancelled: a confirmation dialog may
                // legitimately remain open beyond 30 seconds. Its caller awaits the real result.
                work.Complete(SoftBodyMcpProtocol.Dispatch(work.Request));
            }
        }

        private static bool IsValidToken(string token)
        {
            if (token == null || token.Length < MinimumTokenCharacters || token.Length > MaximumTokenCharacters)
            {
                return false;
            }
            foreach (char character in token)
            {
                if (character <= ' ' || character > '~')
                {
                    return false;
                }
            }
            return true;
        }

        private static byte[] HashToken(string token)
        {
            byte[] bytes = StrictUtf8.GetBytes(token);
            try
            {
                using (SHA256 algorithm = SHA256.Create())
                {
                    return algorithm.ComputeHash(bytes);
                }
            }
            finally
            {
                Array.Clear(bytes, 0, bytes.Length);
            }
        }

        private static bool AcceptsBothResponseTypes(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                return false;
            }
            bool acceptsJson = false;
            bool acceptsEvents = false;
            foreach (string entry in header.Split(','))
            {
                string[] parts = entry.Split(';');
                string mediaType = parts[0].Trim();
                bool acceptableQuality = true;
                bool hasQuality = false;
                for (int index = 1; index < parts.Length; index++)
                {
                    string parameter = parts[index].Trim();
                    int separator = parameter.IndexOf('=');
                    if (separator < 0 || !string.Equals(parameter.Substring(0, separator).Trim(), "q", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (hasQuality || !double.TryParse(parameter.Substring(separator + 1).Trim(), NumberStyles.AllowDecimalPoint,
                            CultureInfo.InvariantCulture, out double quality) || quality <= 0 || quality > 1)
                    {
                        acceptableQuality = false;
                    }
                    hasQuality = true;
                }
                if (!acceptableQuality)
                {
                    continue;
                }
                acceptsJson |= string.Equals(mediaType, JsonMediaType, StringComparison.OrdinalIgnoreCase);
                acceptsEvents |= string.Equals(mediaType, EventStreamMediaType, StringComparison.OrdinalIgnoreCase);
            }
            // MCP explicitly requires both types. Wildcards alone are intentionally insufficient;
            // this server always chooses JSON and never opens an SSE connection.
            return acceptsJson && acceptsEvents;
        }

        private static bool HasJsonContentType(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                return false;
            }
            int separator = header.IndexOf(';');
            string mediaType = (separator < 0 ? header : header.Substring(0, separator)).Trim();
            return string.Equals(mediaType, JsonMediaType, StringComparison.OrdinalIgnoreCase);
        }

        private static void AbortContext(HttpListenerContext context)
        {
            try { context.Response.Abort(); }
            catch (Exception) { /* Best-effort cleanup, including disposed listener/response handles. */ }
        }

        private static async Task<T> AwaitIoAsync<T>(Task<T> operation, CancellationToken cancellation)
        {
            var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (cancellation.Register(() => cancelled.TrySetResult(true)))
            {
                if (await Task.WhenAny(operation, cancelled.Task).ConfigureAwait(false) != operation)
                {
                    ObserveAbandonedIo(operation);
                    throw new OperationCanceledException(cancellation);
                }
                return await operation.ConfigureAwait(false);
            }
        }

        private static async Task AwaitIoAsync(Task operation, CancellationToken cancellation)
        {
            var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (cancellation.Register(() => cancelled.TrySetResult(true)))
            {
                if (await Task.WhenAny(operation, cancelled.Task).ConfigureAwait(false) != operation)
                {
                    ObserveAbandonedIo(operation);
                    throw new OperationCanceledException(cancellation);
                }
                await operation.ConfigureAwait(false);
            }
        }

        private static void ObserveAbandonedIo(Task operation)
        {
            // HttpListener stream cancellation varies by platform. The context is aborted by
            // the worker's finally block; observe any exception from its outstanding IO task.
            _ = operation.ContinueWith(completed => { _ = completed.Exception; }, CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }

        private sealed class ServerRuntime
        {
            internal readonly int Port;
            private readonly byte[] _tokenHash;
            private readonly string _expectedHost;
            private readonly HttpListener _listener = new HttpListener();
            private readonly CancellationTokenSource _stop = new CancellationTokenSource();
            private readonly SemaphoreSlim _requestsAvailable = new SemaphoreSlim(0, MaximumQueuedRequests);
            private readonly object _requestLock = new object();
            private readonly Queue<HttpListenerContext> _requests = new Queue<HttpListenerContext>();
            private readonly object _dispatchLock = new object();
            private readonly Queue<MainThreadWork> _dispatches = new Queue<MainThreadWork>();
            private int _stopping;
            private int _listening;
            private string _failureMessage;

            internal bool IsStopping => Volatile.Read(ref _stopping) != 0;
            internal bool IsRunning => Volatile.Read(ref _listening) != 0 && !IsStopping;
            internal string FailureMessage => Volatile.Read(ref _failureMessage);

            internal ServerRuntime(int port, byte[] tokenHash)
            {
                Port = port;
                _tokenHash = tokenHash;
                _expectedHost = LoopbackHost + ":" + port.ToString(CultureInfo.InvariantCulture);
                _listener.Prefixes.Add("http://" + _expectedHost + EndpointPath);
                _listener.IgnoreWriteExceptions = true;
            }

            internal void Begin()
            {
                _ = Task.Run(RunAsync);
            }

            internal void RequestStop()
            {
                lock (_dispatchLock)
                {
                    if (IsStopping)
                    {
                        return;
                    }
                    // Starting a dispatch and marking the runtime stopped share this gate.
                    // A dequeued-but-unstarted tool can never slip through during shutdown.
                    Volatile.Write(ref _stopping, 1);
                    while (_dispatches.Count != 0)
                    {
                        _dispatches.Dequeue().Cancel(StoppedMessage);
                    }
                    // Callbacks only complete promises, never perform IO or call Unity APIs.
                    // Keep cancellation inside the gate so lifetime cleanup cannot dispose it first.
                    _stop.Cancel();
                }
                // Close is a cancellation/handle-release operation, not an IO wait. Do not queue
                // it: beforeAssemblyReload must release the socket before this domain disappears.
                // Network reads/writes, parsing, binding, and request cleanup all stay on workers.
                CloseListener();
            }

            internal bool TryDequeueDispatch(out MainThreadWork work, out bool started)
            {
                lock (_dispatchLock)
                {
                    started = false;
                    if (_dispatches.Count == 0)
                    {
                        work = null;
                        return false;
                    }
                    work = _dispatches.Dequeue();
                    if (IsStopping)
                    {
                        work.Cancel(StoppedMessage);
                    }
                    else
                    {
                        started = work.TryStart();
                    }
                    return true;
                }
            }

            private async Task RunAsync()
            {
                Task[] workers = Array.Empty<Task>();
                try
                {
                    if (IsStopping)
                    {
                        return;
                    }
                    _listener.Start();
                    if (IsStopping)
                    {
                        return;
                    }
                    Volatile.Write(ref _listening, 1);
                    workers = new Task[MaximumConcurrentRequests];
                    for (int index = 0; index < workers.Length; index++)
                    {
                        workers[index] = WorkerLoopAsync();
                    }
                    await AcceptLoopAsync().ConfigureAwait(false);
                }
                catch (HttpListenerException exception)
                {
                    if (!IsStopping)
                    {
                        Volatile.Write(ref _failureMessage, "The local MCP listener could not bind or continue (HTTP listener error " +
                            exception.ErrorCode.ToString(CultureInfo.InvariantCulture) + "). Check the port and loopback listener permissions.");
                    }
                }
                catch (ObjectDisposedException)
                {
                    if (!IsStopping)
                    {
                        Volatile.Write(ref _failureMessage, "The local MCP listener closed unexpectedly.");
                    }
                }
                catch (Exception)
                {
                    if (!IsStopping)
                    {
                        Volatile.Write(ref _failureMessage, "The local MCP listener failed. Check platform support and loopback listener permissions.");
                    }
                }
                finally
                {
                    RequestStop();
                    Volatile.Write(ref _listening, 0);
                    CloseListener();
                    lock (_requestLock)
                    {
                        while (_requests.Count != 0)
                        {
                            AbortContext(_requests.Dequeue());
                        }
                    }
                    try { await Task.WhenAll(workers).ConfigureAwait(false); }
                    catch (Exception) { /* Workers only own network requests; never log their payloads. */ }
                    Array.Clear(_tokenHash, 0, _tokenHash.Length);
                    _requestsAvailable.Dispose();
                    _stop.Dispose();
                }
            }

            private async Task AcceptLoopAsync()
            {
                while (!IsStopping)
                {
                    HttpListenerContext context;
                    try
                    {
                        context = await _listener.GetContextAsync().ConfigureAwait(false);
                    }
                    catch (HttpListenerException) when (IsStopping) { break; }
                    catch (ObjectDisposedException) when (IsStopping) { break; }

                    bool queued = false;
                    lock (_requestLock)
                    {
                        if (!IsStopping && _requests.Count < MaximumQueuedRequests)
                        {
                            _requests.Enqueue(context);
                            _requestsAvailable.Release();
                            queued = true;
                        }
                    }
                    if (!queued)
                    {
                        // Never allocate another processing task for overflow. Empty 503 responses
                        // also avoid allowing a slow reader to hold up the accept loop.
                        try
                        {
                            context.Response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
                            context.Response.ContentLength64 = 0;
                            context.Response.KeepAlive = false;
                            context.Response.Close();
                        }
                        catch (Exception) { AbortContext(context); }
                    }
                }
            }

            private async Task WorkerLoopAsync()
            {
                while (!IsStopping)
                {
                    try { await _requestsAvailable.WaitAsync(_stop.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }

                    HttpListenerContext context;
                    lock (_requestLock)
                    {
                        if (_requests.Count == 0)
                        {
                            continue;
                        }
                        context = _requests.Dequeue();
                    }
                    try
                    {
                        if (!IsStopping)
                        {
                            await HandleAsync(context).ConfigureAwait(false);
                        }
                    }
                    finally
                    {
                        AbortContext(context);
                    }
                }
            }

            private SoftBodyMcpReply ValidateTransport(HttpListenerContext context)
            {
                HttpListenerRequest request = context.Request;
                IPAddress address = request.RemoteEndPoint?.Address;
                if (address == null || !IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address) ||
                    !string.Equals(request.Headers["Host"], _expectedHost, StringComparison.Ordinal))
                {
                    return new SoftBodyMcpReply(HttpStatusCode.Forbidden);
                }
                // Reject even an empty Origin header: browser clients are deliberately unsupported.
                if (request.Headers.GetValues("Origin") != null)
                {
                    return new SoftBodyMcpReply(HttpStatusCode.Forbidden);
                }
                if (!IsAuthorized(request.Headers["Authorization"]))
                {
                    context.Response.Headers["WWW-Authenticate"] = "Bearer realm=\"SpriteSoftBody2D\"";
                    return new SoftBodyMcpReply(HttpStatusCode.Unauthorized);
                }
                if (!string.Equals(request.RawUrl, EndpointPath, StringComparison.Ordinal))
                {
                    return new SoftBodyMcpReply(HttpStatusCode.NotFound);
                }
                if (!string.Equals(request.HttpMethod, "POST", StringComparison.Ordinal))
                {
                    context.Response.Headers["Allow"] = "POST";
                    return new SoftBodyMcpReply(HttpStatusCode.MethodNotAllowed);
                }
                string version = request.Headers[ProtocolVersionHeader] ?? SoftBodyMcpProtocol.CompatibilityVersion;
                if (!SoftBodyMcpProtocol.IsSupportedVersion(version))
                {
                    return new SoftBodyMcpReply(HttpStatusCode.BadRequest);
                }
                if (!HasJsonContentType(request.ContentType) ||
                    (!string.IsNullOrEmpty(request.Headers["Content-Encoding"]) &&
                     !string.Equals(request.Headers["Content-Encoding"], "identity", StringComparison.OrdinalIgnoreCase)))
                {
                    return new SoftBodyMcpReply(HttpStatusCode.UnsupportedMediaType);
                }
                if (!AcceptsBothResponseTypes(request.Headers["Accept"]))
                {
                    return new SoftBodyMcpReply(HttpStatusCode.NotAcceptable);
                }
                if (request.ContentLength64 > MaximumBodyBytes)
                {
                    return new SoftBodyMcpReply(HttpStatusCode.RequestEntityTooLarge);
                }
                return null;
            }

            private bool IsAuthorized(string header)
            {
                if (header == null || !header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase) ||
                    header.Length > MaximumTokenCharacters + BearerPrefix.Length)
                {
                    return false;
                }
                byte[] actual = HashToken(header.Substring(BearerPrefix.Length));
                try
                {
                    int difference = 0;
                    // Both SHA-256 digests are always the same fixed length. No secret-dependent
                    // comparison short-circuit or token-length comparison is performed.
                    for (int index = 0; index < HashBytes; index++)
                    {
                        difference |= actual[index] ^ _tokenHash[index];
                    }
                    return difference == 0;
                }
                finally
                {
                    Array.Clear(actual, 0, actual.Length);
                }
            }

            private async Task HandleAsync(HttpListenerContext context)
            {
                try
                {
                    SoftBodyMcpReply reply = ValidateTransport(context);
                    if (reply == null)
                    {
                        string body = await ReadBodyAsync(context.Request).ConfigureAwait(false);
                        SoftBodyMcpRequest request = SoftBodyMcpProtocol.Parse(body, out reply);
                        if (request != null)
                        {
                            reply = await DispatchAsync(request).ConfigureAwait(false);
                        }
                    }
                    await SendAsync(context, reply).ConfigureAwait(false);
                }
                catch (BodyLimitException)
                {
                    await TrySendAsync(context, new SoftBodyMcpReply(HttpStatusCode.RequestEntityTooLarge)).ConfigureAwait(false);
                }
                catch (DecoderFallbackException)
                {
                    await TrySendAsync(context, SoftBodyMcpProtocol.InvalidJson()).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    if (!IsStopping)
                    {
                        await TrySendAsync(context, new SoftBodyMcpReply(HttpStatusCode.RequestTimeout)).ConfigureAwait(false);
                    }
                }
                catch (Exception)
                {
                    if (!IsStopping)
                    {
                        await TrySendAsync(context, new SoftBodyMcpReply(HttpStatusCode.InternalServerError)).ConfigureAwait(false);
                    }
                }
            }

            private async Task<string> ReadBodyAsync(HttpListenerRequest request)
            {
                using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token))
                using (var body = new MemoryStream())
                {
                    deadline.CancelAfter(IoTimeoutMilliseconds);
                    byte[] buffer = new byte[ReadBufferBytes];
                    int totalBytes = 0;
                    while (true)
                    {
                        // Read at most one byte beyond the cap, including for chunked bodies.
                        int wanted = Math.Min(buffer.Length, MaximumBodyBytes - totalBytes + 1);
                        int read = await AwaitIoAsync(request.InputStream.ReadAsync(buffer, 0, wanted, deadline.Token), deadline.Token).ConfigureAwait(false);
                        if (read == 0)
                        {
                            break;
                        }
                        totalBytes += read;
                        if (totalBytes > MaximumBodyBytes)
                        {
                            throw new BodyLimitException();
                        }
                        body.Write(buffer, 0, read);
                    }
                    string json = StrictUtf8.GetString(body.GetBuffer(), 0, totalBytes);
                    // RFC 8259 permits parsers to ignore a UTF-8 BOM.
                    return json.Length != 0 && json[0] == '\uFEFF' ? json.Substring(1) : json;
                }
            }

            private async Task<SoftBodyMcpReply> DispatchAsync(SoftBodyMcpRequest request)
            {
                var work = new MainThreadWork(request);
                using (var deadline = new CancellationTokenSource())
                using (_stop.Token.Register(() => work.Cancel(StoppedMessage)))
                using (deadline.Token.Register(() => work.Cancel(DeadlineMessage)))
                {
                    deadline.CancelAfter(DispatchDeadlineMilliseconds);
                    lock (_dispatchLock)
                    {
                        if (IsStopping)
                        {
                            work.Cancel(StoppedMessage);
                        }
                        else if (_dispatches.Count >= MaximumPendingDispatches)
                        {
                            work.Cancel("The Unity Editor dispatch queue is full; retry later. No tool was run.");
                        }
                        else
                        {
                            _dispatches.Enqueue(work);
                        }
                    }
                    // Do not race the task with a generic timeout: only pending work can expire.
                    return await work.Completion.ConfigureAwait(false);
                }
            }

            private async Task SendAsync(HttpListenerContext context, SoftBodyMcpReply reply)
            {
                _stop.Token.ThrowIfCancellationRequested();
                HttpListenerResponse response = context.Response;
                response.StatusCode = (int)reply.Status;
                response.KeepAlive = false;
                response.Headers["Cache-Control"] = "no-store";
                response.Headers["X-Content-Type-Options"] = "nosniff";
                byte[] bytes = reply.Body == null ? Array.Empty<byte>() : StrictUtf8.GetBytes(reply.Body.ToString(Formatting.None));
                response.ContentLength64 = bytes.Length;
                if (reply.Body != null)
                {
                    response.ContentType = JsonMediaType;
                    response.ContentEncoding = StrictUtf8;
                }
                if (bytes.Length != 0)
                {
                    using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token))
                    {
                        deadline.CancelAfter(IoTimeoutMilliseconds);
                        await AwaitIoAsync(response.OutputStream.WriteAsync(bytes, 0, bytes.Length, deadline.Token), deadline.Token).ConfigureAwait(false);
                    }
                }
                response.Close();
            }

            private async Task TrySendAsync(HttpListenerContext context, SoftBodyMcpReply reply)
            {
                try { await SendAsync(context, reply).ConfigureAwait(false); }
                catch (Exception) { /* A disconnected, stopped, or timed-out client needs no log. */ }
            }

            private void CloseListener()
            {
                try { _listener.Close(); }
                catch (ObjectDisposedException) { }
                catch (HttpListenerException) { }
                catch (InvalidOperationException) { }
                catch (Exception) { /* Shutdown must not throw into editor lifecycle callbacks. */ }
            }
        }

        private sealed class MainThreadWork
        {
            private const int Pending = 0;
            private const int Started = 1;
            private const int Cancelled = 2;
            private const int Completed = 3;
            internal readonly SoftBodyMcpRequest Request;
            private readonly TaskCompletionSource<SoftBodyMcpReply> _completion =
                new TaskCompletionSource<SoftBodyMcpReply>(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly long _deadline = Stopwatch.GetTimestamp() +
                Stopwatch.Frequency * DispatchDeadlineMilliseconds / MillisecondsPerSecond;
            private int _state = Pending;

            internal Task<SoftBodyMcpReply> Completion => _completion.Task;

            internal MainThreadWork(SoftBodyMcpRequest request)
            {
                Request = request;
            }

            internal bool TryStart()
            {
                if (Stopwatch.GetTimestamp() >= _deadline)
                {
                    Cancel(DeadlineMessage);
                    return false;
                }
                return Interlocked.CompareExchange(ref _state, Started, Pending) == Pending;
            }

            internal void Cancel(string message)
            {
                if (Interlocked.CompareExchange(ref _state, Cancelled, Pending) == Pending)
                {
                    _completion.TrySetResult(SoftBodyMcpProtocol.Unavailable(Request, message));
                }
            }

            internal void Complete(SoftBodyMcpReply reply)
            {
                Interlocked.Exchange(ref _state, Completed);
                _completion.TrySetResult(reply);
            }
        }

        private sealed class BodyLimitException : Exception { }
    }
}
#endif
