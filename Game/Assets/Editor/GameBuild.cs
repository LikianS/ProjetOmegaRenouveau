using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Build Windows, depuis le menu Tools ou en ligne de commande (-executeMethod GameBuild.Windows).</summary>
public static class GameBuild
{
    private const string OutputPath = "../Builds/Windows/ProjetOmegaRenouveau.exe";

    [MenuItem("Tools/Build Windows")]
    public static void Windows()
    {
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = OutputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.StrictMode
        };

        BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
        Debug.Log($"Build {summary.result} : {summary.totalErrors} erreur(s), {summary.totalSize / (1024 * 1024)} Mo, {summary.totalTime}");
        if (Application.isBatchMode)
            EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
