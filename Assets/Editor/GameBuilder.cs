using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TacticalStrike.EditorTools
{
    /// <summary>Creates the playable scene and produces all platform builds.</summary>
    public static class GameBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string ProductName = "Tactical Strike";
        private const string CompanyName = "Apex Studio";
        private const string AndroidId = "com.apexstudio.tacticalstrike";

        [MenuItem("Tactical Strike/Rebuild Scene")]
        public static void RebuildScene()
        {
            CreateScene();
            Debug.Log("Scene written to " + ScenePath);
        }

        [MenuItem("Tactical Strike/Build All Platforms")]
        public static void BuildAll()
        {
            ConfigureProject();
            CreateScene();
            BuildDesktop(BuildTarget.StandaloneWindows64, "Builds/Windows/TacticalStrike.exe");
            BuildDesktop(BuildTarget.StandaloneLinux64, "Builds/Linux/TacticalStrike.x86_64");
            BuildDesktop(BuildTarget.StandaloneOSX, "Builds/macOS/TacticalStrike.app");
            BuildAndroid();
            Debug.Log("ALL BUILDS COMPLETE");
        }

        [MenuItem("Tactical Strike/Build Windows")]
        public static void BuildWindows()
        {
            ConfigureProject();
            CreateScene();
            BuildDesktop(BuildTarget.StandaloneWindows64, "Builds/Windows/TacticalStrike.exe");
        }

        [MenuItem("Tactical Strike/Build Linux")]
        public static void BuildLinux()
        {
            ConfigureProject();
            CreateScene();
            BuildDesktop(BuildTarget.StandaloneLinux64, "Builds/Linux/TacticalStrike.x86_64");
        }

        [MenuItem("Tactical Strike/Build macOS")]
        public static void BuildMac()
        {
            ConfigureProject();
            CreateScene();
            BuildDesktop(BuildTarget.StandaloneOSX, "Builds/macOS/TacticalStrike.app");
        }

        [MenuItem("Tactical Strike/Build Android APK")]
        public static void BuildAndroid()
        {
            ConfigureProject();
            CreateScene();

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            // ARM64 Android builds require IL2CPP. Keep both ABIs enabled so the APK
            // runs on 32-bit legacy devices and current 64-bit phones.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.bundleVersionCode = 1;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.useAPKExpansionFiles = false;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;

            Build("Builds/Android/TacticalStrike.apk", BuildTarget.Android, BuildTargetGroup.Android);
        }

        private static void ConfigureProject()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.macRetinaSupport = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.02f, 0.03f, 0.05f);
            QualitySettings.vSyncCount = 1;
            var graphicsAsset = AssetDatabase.LoadMainAssetAtPath("ProjectSettings/GraphicsSettings.asset");
            var graphicsSettings = new SerializedObject(graphicsAsset);
            var runtimeShaders = graphicsSettings.FindProperty("m_AlwaysIncludedShaders");
            foreach (string shaderName in new[] { "Standard", "Unlit/Color", "Sprites/Default", "Skybox/Procedural" })
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null) continue;
                bool alreadyIncluded = false;
                for (int i = 0; i < runtimeShaders.arraySize; i++)
                    if (runtimeShaders.GetArrayElementAtIndex(i).objectReferenceValue == shader) alreadyIncluded = true;
                if (!alreadyIncluded)
                {
                    int index = runtimeShaders.arraySize++;
                    runtimeShaders.GetArrayElementAtIndex(index).objectReferenceValue = shader;
                }
            }
            graphicsSettings.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log("Project configured for " + ProductName);
        }

        public static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new Exception("Failed to save scene " + ScenePath);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        private static void BuildDesktop(BuildTarget target, string path)
        {
            Build(path, target, BuildTargetGroup.Standalone);
        }

        private static void Build(string path, BuildTarget target, BuildTargetGroup group)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                targetGroup = group,
                options = BuildOptions.None
            };

            Debug.Log("BUILD START " + target + " -> " + path);
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("BUILD FAILED " + target + " (" + summary.result + "), errors: " + summary.totalErrors);
                throw new Exception("Build failed for " + target + ": " + summary.result);
            }

            long size = 0;
            if (File.Exists(path)) size = new FileInfo(path).Length;
            else if (Directory.Exists(path)) size = DirectorySize(new DirectoryInfo(path));

            Debug.Log("BUILD OK " + target + " -> " + path + " (" + (size / (1024f * 1024f)).ToString("0.0") + " MB)");
        }

        private static long DirectorySize(DirectoryInfo dir)
        {
            long total = 0;
            foreach (FileInfo file in dir.GetFiles("*", SearchOption.AllDirectories)) total += file.Length;
            return total;
        }
    }
}
