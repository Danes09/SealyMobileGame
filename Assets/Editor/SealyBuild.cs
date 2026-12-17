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
