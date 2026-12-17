using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PetRescue.EditorTools
{
    /// <summary>Builds the Android APK into the project's Builds folder.</summary>
    public static class PetRescueBuild
    {
        const string OutputFolder = "Builds";
        const string ApkName = "ArtPetRescue.apk";

        [MenuItem("Pet Rescue/Build APK")]
        public static void BuildApk()
        {
            PetRescueSetup.ConfigurePlayer();
            AssetDatabase.SaveAssets();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;

            Directory.CreateDirectory(OutputFolder);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/PetRescue.unity" },
                locationPathName = Path.Combine(OutputFolder, ApkName),
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };

            Debug.Log("[PetRescue] Building APK…");
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
                Debug.Log($"[PetRescue] APK built: {Path.GetFullPath(options.locationPathName)} " +
                          $"({summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalMinutes:0.0} min)");
            else
                throw new System.InvalidOperationException($"[PetRescue] APK build {summary.result}: {summary.totalErrors} error(s). See the Console.");
        }
    }
}
