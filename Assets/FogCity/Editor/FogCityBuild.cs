using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FogCity.Editor
{
    public static class FogCityBuild
    {
        private const string EntryScene = "Assets/FogCity/Scenes/FogCity.unity";

        [MenuItem("Fog City/Build macOS")]
        public static void BuildMacOS()
        {
            const BuildTarget target = BuildTarget.StandaloneOSX;
            EnsureSupported(target, "macOS Build Support");

            NamedBuildTarget standalone = NamedBuildTarget.Standalone;
            int previousArchitecture = PlayerSettings.GetArchitecture(standalone);
            try
            {
                PlayerSettings.SetArchitecture(standalone, (int)OSArchitecture.x64ARM64);
                Build(target, "Builds/FogCity-macOS/FogCity.app");
            }
            finally
            {
                PlayerSettings.SetArchitecture(standalone, previousArchitecture);
            }
        }

        [MenuItem("Fog City/Build Windows x64")]
        public static void BuildWindows()
        {
            const BuildTarget target = BuildTarget.StandaloneWindows64;
            EnsureSupported(target, "Windows Build Support");
            Build(target, "Builds/FogCity-Windows/FogCity.exe");
        }

        private static void EnsureSupported(BuildTarget target, string module)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                throw new BuildFailedException(
                    $"Unity cannot build {target} on this host. Install {module} in Unity Hub, " +
                    "or open the project in Unity on a host that supports that target.");
            }
        }

        private static void Build(BuildTarget target, string output)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(EntryScene) == null)
                throw new BuildFailedException($"Could not load the Fog City entry scene at {EntryScene}.");

            string outputPath = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { EntryScene },
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    $"Fog City build for {target} {report.summary.result}. See the build log for details.");
            }

            Debug.Log($"Fog City build created at {report.summary.outputPath}");
        }
    }
}
