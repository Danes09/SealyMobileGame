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

    public const string ApkPath = "Builds/Android/SealyBounce.apk";

    [MenuItem("Sealy Bounce/Build/Android test APK")]
    public static void BuildAndroidFromMenu()
    {
        BuildReport report = BuildAndroid();
        if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(ApkPath);
    }

    [MenuItem("Sealy Bounce/Build/Android APK for every phone (32 + 64-bit, slow)")]
    public static void BuildAndroidEveryPhoneFromMenu()
    {
        BuildReport report = BuildAndroid(true);
        if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(ApkPath);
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
        BuildReport report = BuildPipeline.BuildPlayer(options);
        PlayerSettings.Android.targetArchitectures = oldPhones;   // only for this build
        BuildSummary summary = report.summary;
        Debug.Log("SEALY BUILD " + summary.result + ": " + summary.outputPath + ", " + (summary.totalSize / (1024 * 1024)) + " MB, "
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
