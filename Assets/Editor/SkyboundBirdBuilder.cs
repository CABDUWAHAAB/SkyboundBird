using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class SkyboundBirdBuilder
{
    // Command line: Unity -batchmode -executeMethod SkyboundBirdBuilder.BuildWebGL -buildOutput <folder>
    public static void BuildWebGL()
    {
        string[] args = Environment.GetCommandLineArgs();
        int outputIndex = Array.IndexOf(args, "-buildOutput");
        string output = outputIndex >= 0 && outputIndex + 1 < args.Length ? args[outputIndex + 1] : "Builds/WebGL";
        BuildReport report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, output, BuildTarget.WebGL, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"WebGL build failed: {report.summary.result}");
    }
}
