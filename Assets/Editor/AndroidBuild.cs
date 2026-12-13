using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowProtocol.Editor
{
    public static class AndroidBuild
    {
        private const string ScenePath = "Assets/Scenes/BrokenArrow_Prototype.unity";

        public static void Build()
        {
            ShadowProtocolSceneBuilder.BuildPrototypeScene();

            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Broken Arrow scene was not generated.", ScenePath);

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.jusu.shadowprotocol");
            PlayerSettings.productName = "SHADOW PROTOCOL";
            PlayerSettings.companyName = "JUSU TECH TEAM";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            string outputPath = Environment.GetEnvironmentVariable("SHADOW_APK_PATH");
            if (string.IsNullOrWhiteSpace(outputPath))
                outputPath = "Build/Android/ShadowProtocol-BrokenArrow.apk";

            string directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("Android build failed: " + report.summary.result +
                    " (" + report.summary.totalErrors + " errors).");
            }

            Debug.Log("SHADOW PROTOCOL Android APK created: " + outputPath +
                " | Size: " + report.summary.totalSize + " bytes");
        }
    }
}
