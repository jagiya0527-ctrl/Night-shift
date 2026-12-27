using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PierTools
{
    [MenuItem("Pier 09/Run duel tests")]
    public static void RunTests()
    {
        DuelTests.Run(); LifeTests.Run();
        Debug.Log("Pier 09 duel tests passed.");
    }

    [MenuItem("Pier 09/Build Windows player")]
    public static void BuildWindows()
    {
        RunTests();
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/NightShift/Pier09.unity" },
            locationPathName = "Builds/Windows/NightShift.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report == null || report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Windows build failed. See the Unity console for details.");
        Debug.Log("Built " + report.summary.outputPath);
    }
}

