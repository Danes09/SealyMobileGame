using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Developer self-test inside the built game. Does nothing unless the game is started with
///   SealyBounce.exe -batchmode -sealyTest "C:\some\folder" [-sealyPart menu|boss|power|look|bosses|aim|phone|seal|tuf|picks|sets|prizes|lessons|puppets|levels|winsa|winsb]
/// Then it plays the steps in SealySelfTest.Script.cs, writes results.txt and screenshots
/// to that folder and quits. With -batchmode no window is shown.
/// </summary>
public partial class SealySelfTest : MonoBehaviour
{
    static string dir;
    static readonly StringBuilder results = new StringBuilder();
    static readonly List<string> errors = new List<string>();
    static int passed, failed;
    static Action atEnd;     // puts a changed saved game back, also when a script stops halfway

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        dir = Arg("-sealyTest");
        if (dir == null) return;
        Application.logMessageReceived += OnLog;
        Application.runInBackground = true;
        Seals.TestPick = Seals.Kind.Sealy;      // whatever seal is chosen on this PC
        Cosmetics.TestLook = new string[0];     // and whatever it wears: no set bonus in the measurements
        PrizeMachine.Frozen = true;             // wins in the tests give no tickets
        // As fast as a phone, not 1000 pictures a second: truer, and several parts can run at once.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        var go = new GameObject("SealySelfTest");
        DontDestroyOnLoad(go);
        go.AddComponent<SealySelfTest>();
    }

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }

    IEnumerator Start()
    {
        var steps = Flatten(Script(Arg("-sealyPart")));
        while (true)
        {
            bool more;
            try { more = steps.MoveNext(); }
            catch (Exception e) { results.AppendLine("TEST SCRIPT EXCEPTION: " + e); more = false; }
            if (!more) break;
            yield return new WaitForSecondsRealtime((float)Convert.ToDouble(steps.Current));
        }
        if (atEnd != null) atEnd();
        results.Insert(0, "passed=" + passed + " failed=" + failed + " gameErrors=" + errors.Count + "\n");
        foreach (var e in errors) results.AppendLine("GAME ERROR " + e);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "results.txt"), results.ToString());
        Application.Quit();
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (errors.Count < 25) errors.Add(type + ": " + message + " | " + (stack ?? "").Split('\n').FirstOrDefault());
    }

    static IEnumerator Flatten(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var top = stack.Peek();
            if (!top.MoveNext()) { stack.Pop(); continue; }
            var child = top.Current as IEnumerator;
            if (child != null) { stack.Push(child); continue; }
            yield return top.Current ?? (object)0.0;
        }
    }

    static void Check(bool ok, string what) { if (ok) passed++; else failed++; results.AppendLine((ok ? "PASS " : "FAIL ") + what); }
    static void Note(string what) { results.AppendLine("NOTE " + what); }
    static T[] All<T>() where T : UnityEngine.Object { return FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None); }
    static double Now { get { return Time.realtimeSinceStartupAsDouble; } }

    /// <summary>Renders the camera and every overlay canvas into a picture, 1080x1920 unless told otherwise (works with no window).</summary>
    static void Shot(string name, int width = 1080, int height = 1920)
    {
        Camera cam = Camera.main;
        if (cam == null) { Note("no camera for " + name); return; }
        var rt = new RenderTexture(width, height, 24);
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        var orders = canvases.Select(c => c.sortingOrder).ToArray();
        cam.targetTexture = rt;
        foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; c.sortingOrder = Mathf.Min(c.sortingOrder + 20000, 32767); }
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        for (int i = 0; i < canvases.Length; i++) { canvases[i].renderMode = RenderMode.ScreenSpaceOverlay; canvases[i].sortingOrder = orders[i]; }
        Canvas.ForceUpdateCanvases();
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
        rt.Release();
    }

    static void Calm()
    {
        foreach (var s in All<ObjectSpawner>()) s.enabled = false;
        foreach (var m in All<SeaMine>()) m.gameObject.SetActive(false);
        foreach (var c in All<FallingCrate>()) Destroy(c.gameObject);
        foreach (var p in All<ProjectileScript>()) Destroy(p.gameObject);
        foreach (var b in All<MiniBossScript>()) b.enabled = false;
        foreach (var b in All<PolarBearScript>()) b.enabled = false;
        if (PlayerManagerScript.Instance != null) { PlayerManagerScript.Instance.isInvulnerable = true; PlayerManagerScript.Instance.playerHealth = 9999; }
    }
}
