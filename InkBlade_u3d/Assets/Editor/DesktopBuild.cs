using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace InkBlade.Editor
{
    public static class DesktopBuild
    {
        [MenuItem("InkBlade/Build/macOS")]
        public static void BuildMacOS()
        {
            Build(BuildTarget.StandaloneOSX, "Builds/macOS/InkBlade.app");
        }

        [MenuItem("InkBlade/Build/Windows x64")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/InkBlade.exe");
        }

        private static void Build(BuildTarget target, string outputPath)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                throw new BuildFailedException($"Install the Unity build support module for {target}.");
            }

            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                throw new BuildFailedException($"Switch the active platform to {target} in File > Build Settings and retry.");
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = target,
                subtarget = (int)StandaloneBuildSubtarget.Player,
                locationPathName = outputPath,
                options = BuildOptions.StrictMode
            });

            if (report == null)
            {
                throw new BuildFailedException($"{target} produced no build report. See the preceding Editor log.");
            }

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"{target} build ended with {report.summary.result}.");
            }
        }
    }
}
