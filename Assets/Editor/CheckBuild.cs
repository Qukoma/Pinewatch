using UnityEditor;
using System.Linq;
public static class CheckBuild
{
    public static void Run()
    {
        PinewatchBuilder.Open();
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
            target = BuildTarget.StandaloneWindows64,
            locationPathName = "Builds/QA/Check.exe",
            extraScriptingDefines = new[]{"PINEWATCH_TEST"}
        });
        if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new System.Exception("Test build failed");
    }
}
