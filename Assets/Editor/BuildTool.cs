using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Solverde.EditorTools
{
    /// <summary>Build Windows 64 bits. Menu Solverde > Gerar build Windows, ou -executeMethod Solverde.EditorTools.BuildTool.Windows</summary>
    public static class BuildTool
    {
        public const string Output = "Build/Windows/" + ProjectSetup.GameName + ".exe";

        [MenuItem("Solverde/Gerar build Windows")]
        public static void Windows()
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = CityBuilder.ScenePaths,
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            BuildSummary s = report.summary;
            if (s.result != BuildResult.Succeeded) throw new InvalidOperationException("Build falhou: " + s.result + ", " + s.totalErrors + " erros");
            Debug.Log($"Build Windows pronta em {Output}: {s.totalSize / 1048576f:F1} MB, {s.totalTime.TotalSeconds:F0} s, {s.totalWarnings} avisos");
        }
    }
}
