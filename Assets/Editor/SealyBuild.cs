using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Makes a Windows .exe for quick testing on a PC: Sealy Bounce > Build > Windows test build.
/// The game is portrait, so the .exe opens in a phone-shaped window instead of full screen.
/// Output: Builds/Windows/SealyBounce.exe (the Builds folder is ignored by git).
/// </summary>
public static class SealyBuild
{
    public const string ExePath = "Builds/Windows/SealyBounce.exe";

    [MenuItem("Sealy Bounce/Build/Windows test build")]
    public static void BuildWindowsFromMenu()
    {
        BuildReport report = BuildWindows();
        if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(ExePath);
    }

    // Entry point for the command line: Unity.exe -batchmode -quit -executeMethod SealyBuild.BuildWindowsBatch
    public static void BuildWindowsBatch()
    {
        BuildReport report = BuildWindows();
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    private const string ApkPath = "Builds/Android/SealyBounce.apk";     // while building; the finished file gets its version in the name
    private static string finishedApk = ApkPath;

    /// <summary>Builds/Android/SealyBounce_v0.2.apk</summary>
    public static string ApkName(string version) { return ApkPath.Replace(".apk", "_v" + version + ".apk"); }

    /// <summary>The next version: 0.1, 0.2 ... 0.9, 0.10. For a big step (1.0), type it in Player Settings and the count goes on from there.</summary>
    public static string NextVersion(string version)
    {
        var parts = (version ?? "").Split('.');
        int last;
        if (parts.Length < 2 || !int.TryParse(parts[parts.Length - 1], out last)) return version + ".1";
        parts[parts.Length - 1] = (last + 1).ToString();
        return string.Join(".", parts);
    }

    [MenuItem("Sealy Bounce/Build/Android test APK")]
    public static void BuildAndroidFromMenu()
    {
        BuildReport report = BuildAndroid();
        if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(finishedApk);
    }

    [MenuItem("Sealy Bounce/Build/Android APK for every phone (32 + 64-bit, slow)")]
    public static void BuildAndroidEveryPhoneFromMenu()
    {
        BuildReport report = BuildAndroid(true);
        if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(finishedApk);
    }

    // Command line: the same as BuildAndroidBatch, for every phone.
    public static void BuildAndroidEveryPhoneBatch()
    {
        BuildReport report = BuildAndroid(true);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // Entry point for the command line: Unity.exe -batchmode -quit -buildTarget Android -executeMethod SealyBuild.BuildAndroidBatch
    public static void BuildAndroidBatch()
    {
        BuildReport report = BuildAndroid();
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    /// <summary>
    /// A test APK to sideload on a phone, signed with Unity's debug key (not for the Play Store).
    /// 64-bit phones only by default: the 32-bit version means compiling all the code a second time.
    /// everyPhone adds 32-bit for old phones (use it for the release).
    /// Every APK gets its own version: in the main menu, in the file name and for Android. Commit ProjectSettings.asset after a build,
    /// so the count goes on for everybody. A build that fails does not use up a number.
    /// </summary>
    private static BuildReport BuildAndroid(bool everyPhone = false)
    {
        var android = UnityEditor.Build.NamedBuildTarget.Android;
        string oldId = PlayerSettings.GetApplicationIdentifier(android);
        if (string.IsNullOrEmpty(oldId) || oldId.Contains("DefaultCompany"))
            PlayerSettings.SetApplicationIdentifier(android, "com.musidevgames.sealybounce");
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        AndroidArchitecture oldPhones = PlayerSettings.Android.targetArchitectures;
        PlayerSettings.Android.targetArchitectures = everyPhone ? AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 : AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        EditorUserBuildSettings.buildAppBundle = false;

        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        string oldVersion = PlayerSettings.bundleVersion, version = NextVersion(oldVersion);
        int oldCode = PlayerSettings.Android.bundleVersionCode;
        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = oldCode + 1;
        bool done = false;
        BuildReport report;
        try
        {
            report = BuildPipeline.BuildPlayer(options);
            done = report.summary.result == BuildResult.Succeeded;
        }
        finally
        {
            PlayerSettings.Android.targetArchitectures = oldPhones;   // only for this build
            if (!done) { PlayerSettings.bundleVersion = oldVersion; PlayerSettings.Android.bundleVersionCode = oldCode; }
            AssetDatabase.SaveAssets();
        }
        if (done)
        {
            finishedApk = ApkName(version);
            if (File.Exists(finishedApk)) File.Delete(finishedApk);
            File.Move(ApkPath, finishedApk);
        }
        BuildSummary summary = report.summary;
        Debug.Log("SEALY BUILD " + summary.result + ": " + (done ? finishedApk : summary.outputPath) + ", " + (summary.totalSize / (1024 * 1024)) + " MB, "
                  + summary.totalErrors + " errors, " + summary.totalWarnings + " warnings, " + summary.totalTime.TotalSeconds.ToString("0") + " s");
        return report;
    }

    private static BuildReport BuildWindows()
    {
        // The window settings are only for this build; the project's own values are put back afterwards.
        int oldWidth = PlayerSettings.defaultScreenWidth;
        int oldHeight = PlayerSettings.defaultScreenHeight;
        FullScreenMode oldMode = PlayerSettings.fullScreenMode;
        bool oldResizable = PlayerSettings.resizableWindow;

        PlayerSettings.defaultScreenWidth = 506;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;

        try
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log("SEALY BUILD " + summary.result + ": " + summary.outputPath + ", " + (summary.totalSize / (1024 * 1024)) + " MB, "
                      + summary.totalErrors + " errors, " + summary.totalWarnings + " warnings, " + summary.totalTime.TotalSeconds.ToString("0") + " s");
            return report;
        }
        finally
        {
            PlayerSettings.defaultScreenWidth = oldWidth;
            PlayerSettings.defaultScreenHeight = oldHeight;
            PlayerSettings.fullScreenMode = oldMode;
            PlayerSettings.resizableWindow = oldResizable;
        }
    }
}
