#if UNITY_EDITOR
using System;
using System.IO;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RoundBoxGames.SpriteSoftBody2D.Editor.Mcp
{
    /// <summary>Stateless, JSON-only MCP message validation and main-thread dispatch.</summary>
    internal static class SoftBodyMcpProtocol
    {
        internal const string LatestVersion = "2025-11-25";
        internal const string CompatibilityVersion = "2025-03-26";

        private const string PreviousVersion = "2025-06-18";
        private const string JsonRpcVersion = "2.0";
        private const string ServerName = "SpriteSoftBody2D";
        private const string ServerVersion = "0.1.0";
        private const int MaximumJsonDepth = 64;
        private const int UnicodeEscapeDigits = 4;
        private const int ParseErrorCode = -32700;
        private const int InvalidRequestCode = -32600;
        private const int MethodNotFoundCode = -32601;
        private const int InvalidParamsCode = -32602;
        private const int InternalErrorCode = -32603;
        private const int ServerUnavailableCode = -32000;

        /// <summary>Tests a transport protocol version without maintaining a session.</summary>
        internal static bool IsSupportedVersion(string version)
        {
            return version == LatestVersion || version == PreviousVersion || version == CompatibilityVersion;
        }

        /// <summary>Returns the same parse error for invalid JSON text and invalid UTF-8 input.</summary>
        internal static SoftBodyMcpReply InvalidJson()
        {
            return Error(null, ParseErrorCode, "Invalid JSON.", HttpStatusCode.BadRequest);
        }

        /// <summary>Parses a single message on a worker; terminal replies require no editor dispatch.</summary>
        internal static SoftBodyMcpRequest Parse(string json, out SoftBodyMcpReply terminalReply)
        {
            terminalReply = null;
            // JsonTextReader deliberately accepts JavaScript extensions (comments, single
            // quotes, unquoted keys, hex/octal numbers, and trailing commas). MCP uses JSON.
            if (!HasOnlyJsonTokens(json))
            {
                terminalReply = InvalidJson();
                return null;
            }
            JToken root;
            try
            {
                using (var stringReader = new StringReader(json))
                using (var reader = new JsonTextReader(stringReader))
                {
                    reader.DateParseHandling = DateParseHandling.None;
                    reader.MaxDepth = MaximumJsonDepth;
                    root = JToken.ReadFrom(reader, new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    });
                    if (reader.Read())
                    {
                        terminalReply = Error(null, ParseErrorCode, "Invalid JSON.", HttpStatusCode.BadRequest);
                        return null;
                    }
                }
            }
            catch (JsonException)
            {
                terminalReply = Error(null, ParseErrorCode, "Invalid JSON.", HttpStatusCode.BadRequest);
                return null;
            }

            var message = root as JObject;
            if (message == null)
            {
                terminalReply = Error(null, InvalidRequestCode, "A single JSON-RPC object is required; batches are not supported.", HttpStatusCode.BadRequest);
                return null;
            }

            var idProperty = message.Property("id");
            JToken id = idProperty?.Value;
            if (!IsString(message["jsonrpc"]) || (string)message["jsonrpc"] != JsonRpcVersion ||
                (idProperty != null && !IsValidId(id)))
            {
                terminalReply = Error(null, InvalidRequestCode, "Invalid JSON-RPC version or request id.", HttpStatusCode.BadRequest);
                return null;
            }

            var methodProperty = message.Property("method");
            if (methodProperty == null)
            {
                bool hasResult = message.Property("result") != null;
                bool hasError = message.Property("error") != null;
                if (idProperty != null && hasResult != hasError &&
                    message.Property("params") == null && (!hasError || IsValidResponseError(message["error"])))
                {
                    terminalReply = SoftBodyMcpReply.Accepted();
                }
                else
                {
                    terminalReply = Error(id, InvalidRequestCode, "Invalid JSON-RPC response or missing method.", HttpStatusCode.BadRequest);
                }
                return null;
            }

            if (!IsString(methodProperty.Value) || message.Property("result") != null || message.Property("error") != null)
            {
                terminalReply = Error(id, InvalidRequestCode, "Invalid JSON-RPC method or message shape.", HttpStatusCode.BadRequest);
                return null;
            }

            // Never dispatch a notification, including tools/call and unknown notification names.
            // This also accepts notifications/initialized and notifications/cancelled without state.
            if (idProperty == null)
            {
                terminalReply = SoftBodyMcpReply.Accepted();
                return null;
            }

            var parametersProperty = message.Property("params");
            if (parametersProperty != null && !(parametersProperty.Value is JObject))
            {
                terminalReply = Error(id, InvalidParamsCode, "params must be an object.");
                return null;
            }

            return new SoftBodyMcpRequest((string)methodProperty.Value, id, parametersProperty?.Value as JObject ?? new JObject());
        }

        /// <summary>Executes a validated request exclusively on the Unity Editor main thread.</summary>
        internal static SoftBodyMcpReply Dispatch(SoftBodyMcpRequest request)
        {
            try
            {
                switch (request.Method)
                {
                    case "initialize":
                        return Initialize(request);
                    case "ping":
                        return Result(request.Id, new JObject());
                    case "tools/list":
                        if (request.Parameters.Property("cursor") != null)
                        {
                            return Error(request.Id, InvalidParamsCode, "This server does not paginate tools; omit cursor.");
                        }
                        JArray tools = SoftBodyMcpTools.GetTools();
                        if (tools == null)
                        {
                            return Error(request.Id, InternalErrorCode, "Unable to list tools.");
                        }
                        return Result(request.Id, new JObject { ["tools"] = tools });
                    case "tools/call":
                        return CallTool(request);
                    default:
                        return Error(request.Id, MethodNotFoundCode, "Method not found.");
                }
            }
            catch (Exception)
            {
                // Do not expose exception messages, paths, request payloads, or credentials.
                return Error(request.Id, InternalErrorCode, "An internal MCP dispatch error occurred.");
            }
        }

        /// <summary>Builds a retriable transport failure for work that never began executing.</summary>
        internal static SoftBodyMcpReply Unavailable(SoftBodyMcpRequest request, string message)
        {
            return Error(request.Id, ServerUnavailableCode, message, HttpStatusCode.ServiceUnavailable);
        }

        private static SoftBodyMcpReply Initialize(SoftBodyMcpRequest request)
        {
            JObject parameters = request.Parameters;
            if (!IsString(parameters["protocolVersion"]) || string.IsNullOrEmpty((string)parameters["protocolVersion"]) ||
                !IsOptionalObject(parameters, "capabilities") || !IsOptionalObject(parameters, "clientInfo"))
            {
                return Error(request.Id, InvalidParamsCode, "initialize requires a protocolVersion string; capabilities and clientInfo, when supplied, must be objects.");
            }

            string requestedVersion = (string)parameters["protocolVersion"];
            return Result(request.Id, new JObject
            {
                ["protocolVersion"] = IsSupportedVersion(requestedVersion) ? requestedVersion : LatestVersion,
                ["capabilities"] = new JObject
                {
                    ["tools"] = new JObject { ["listChanged"] = false }
                },
                ["serverInfo"] = new JObject { ["name"] = ServerName, ["version"] = ServerVersion },
                ["instructions"] = "Optional, local Unity Editor-only SpriteSoftBody2D tools. No sessions, server events, resources, or prompts. Editor changes may require user confirmation."
            });
        }

        private static SoftBodyMcpReply CallTool(SoftBodyMcpRequest request)
        {
            JToken name = request.Parameters["name"];
            JProperty argumentsProperty = request.Parameters.Property("arguments");
            if (!IsString(name) || string.IsNullOrWhiteSpace((string)name) ||
                (argumentsProperty != null && !(argumentsProperty.Value is JObject)))
            {
                return Error(request.Id, InvalidParamsCode, "tools/call requires a nonempty name string and an arguments object when supplied.");
            }

            JObject arguments = argumentsProperty?.Value as JObject ?? new JObject();
            try
            {
                JObject result = SoftBodyMcpTools.CallTool((string)name, arguments);
                return Result(request.Id, result ?? ToolFailure("The tool returned no result."));
            }
            catch (Exception)
            {
                return Result(request.Id, ToolFailure("Tool execution failed. Check the tool arguments and the Unity Editor state."));
            }
        }

        private static JObject ToolFailure(string text)
        {
            return new JObject
            {
                ["content"] = new JArray(new JObject { ["type"] = "text", ["text"] = text }),
                ["isError"] = true
            };
        }

        private static bool IsString(JToken token)
        {
            return token != null && token.Type == JTokenType.String;
        }

        private static bool IsValidId(JToken id)
        {
            return id != null && (id.Type == JTokenType.String || id.Type == JTokenType.Integer);
        }

        private static bool IsValidResponseError(JToken token)
        {
            var error = token as JObject;
            return error != null && error["code"]?.Type == JTokenType.Integer && IsString(error["message"]);
        }

        private static bool IsOptionalObject(JObject value, string name)
        {
            JProperty property = value.Property(name);
            return property == null || property.Value is JObject;
        }

        private static bool HasOnlyJsonTokens(string json)
        {
            if (json == null)
            {
                return false;
            }
            char previous = '\0';
            int index = 0;
            while (index < json.Length)
            {
                char character = json[index];
                if (IsJsonWhitespace(character))
                {
                    index++;
                    continue;
                }
                if (character == '"')
                {
                    if (!ReadJsonString(json, ref index))
                    {
                        return false;
                    }
                    previous = 'v';
                    continue;
                }
                if (character == '-' || IsDigit(character))
                {
                    if (!ReadJsonNumber(json, ref index))
                    {
                        return false;
                    }
                    previous = 'v';
                    continue;
                }
                if (character == 't' || character == 'f' || character == 'n')
                {
                    string literal = character == 't' ? "true" : character == 'f' ? "false" : "null";
                    if (json.Length - index < literal.Length ||
                        string.CompareOrdinal(json, index, literal, 0, literal.Length) != 0)
                    {
                        return false;
                    }
                    index += literal.Length;
                    if (index < json.Length && !IsJsonDelimiter(json[index]))
                    {
                        return false;
                    }
                    previous = 'v';
                    continue;
                }
                switch (character)
                {
                    case ',':
                        if (previous == '\0' || previous == ',' || previous == '[' || previous == '{' || previous == ':')
                        {
                            return false;
                        }
                        break;
                    case ']':
                    case '}':
                        if (previous == ',')
                        {
                            return false;
                        }
                        break;
                    case '[':
                    case '{':
                    case ':':
                        break;
                    default:
                        return false;
                }
                previous = character;
                index++;
            }
            // JsonTextReader performs structural validation and enforces the depth limit.
            return true;
        }

        private static bool ReadJsonString(string json, ref int index)
        {
            index++;
            while (index < json.Length)
            {
                char character = json[index++];
                if (character == '"')
                {
                    return true;
                }
                if (character < ' ')
                {
                    return false;
                }
                if (character != '\\')
                {
                    continue;
                }
                if (index == json.Length)
                {
                    return false;
                }
                char escape = json[index++];
                if (escape == 'u')
                {
                    for (int digit = 0; digit < UnicodeEscapeDigits; digit++)
                    {
                        if (index == json.Length)
                        {
                            return false;
                        }
                        char hex = json[index++];
                        if (!IsDigit(hex) && !(hex >= 'a' && hex <= 'f') && !(hex >= 'A' && hex <= 'F'))
                        {
                            return false;
                        }
                    }
                }
                else if (escape != '"' && escape != '\\' && escape != '/' && escape != 'b' &&
                         escape != 'f' && escape != 'n' && escape != 'r' && escape != 't')
                {
                    return false;
                }
            }
            return false;
        }

        private static bool ReadJsonNumber(string json, ref int index)
        {
            if (json[index] == '-')
            {
                index++;
            }
            if (index == json.Length || !IsDigit(json[index]))
            {
                return false;
            }
            if (json[index] == '0')
            {
                index++;
            }
            else
            {
                while (index < json.Length && IsDigit(json[index])) { index++; }
            }
            if (index < json.Length && json[index] == '.')
            {
                index++;
                int digitsStart = index;
                while (index < json.Length && IsDigit(json[index])) { index++; }
                if (index == digitsStart) { return false; }
            }
            if (index < json.Length && (json[index] == 'e' || json[index] == 'E'))
            {
                index++;
                if (index < json.Length && (json[index] == '+' || json[index] == '-')) { index++; }
                int digitsStart = index;
                while (index < json.Length && IsDigit(json[index])) { index++; }
                if (index == digitsStart) { return false; }
            }
            return index == json.Length || IsJsonDelimiter(json[index]);
        }

        private static bool IsDigit(char character)
        {
            return character >= '0' && character <= '9';
        }

        private static bool IsJsonWhitespace(char character)
        {
            return character == ' ' || character == '\t' || character == '\r' || character == '\n';
        }

        private static bool IsJsonDelimiter(char character)
        {
            return IsJsonWhitespace(character) || character == '[' || character == ']' ||
                   character == '{' || character == '}' || character == ',' || character == ':';
        }

        private static SoftBodyMcpReply Result(JToken id, JObject result)
        {
            return new SoftBodyMcpReply(HttpStatusCode.OK, new JObject
            {
                ["jsonrpc"] = JsonRpcVersion,
                ["id"] = id.DeepClone(),
                ["result"] = result
            });
        }

        private static SoftBodyMcpReply Error(JToken id, int code, string message, HttpStatusCode status = HttpStatusCode.OK)
        {
            return new SoftBodyMcpReply(status, new JObject
            {
                ["jsonrpc"] = JsonRpcVersion,
                ["id"] = id?.DeepClone() ?? JValue.CreateNull(),
                ["error"] = new JObject { ["code"] = code, ["message"] = message }
            });
        }
    }

    internal sealed class SoftBodyMcpRequest
    {
        internal readonly string Method;
        internal readonly JToken Id;
        internal readonly JObject Parameters;

        internal SoftBodyMcpRequest(string method, JToken id, JObject parameters)
        {
            Method = method;
            Id = id;
            Parameters = parameters;
        }
    }

    internal sealed class SoftBodyMcpReply
    {
        internal readonly HttpStatusCode Status;
        internal readonly JObject Body;

        internal SoftBodyMcpReply(HttpStatusCode status, JObject body = null)
        {
            Status = status;
            Body = body;
        }

        internal static SoftBodyMcpReply Accepted()
        {
            return new SoftBodyMcpReply(HttpStatusCode.Accepted);
        }
    }
}
#endif
