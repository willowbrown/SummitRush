using System;
using System.IO;
using System.Linq;
using Unity.CodeEditor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SummitRush.EditorTools
{
    /// <summary>Creates the scene and settings, and builds the Windows game. See the Summit Rush menu.</summary>
    public static class ProjectSetup
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string IconPath = "Assets/Icon/SummitRush.png";

        [MenuItem("Summit Rush/Set Up Project")]
        public static void Setup()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Game").AddComponent<Game>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "WilBrown Creative";
            PlayerSettings.bundleVersion = "1.0.1";
            PlayerSettings.productName = "Summit Rush";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;

            AssetDatabase.ImportAsset(IconPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            int count = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length;
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, count).ToArray(), IconKind.Application);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Summit Rush/Build Windows Game")]
        public static void Build()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/SummitRush.exe",
                target = BuildTarget.StandaloneWindows64,
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
        }

        [MenuItem("Summit Rush/Build Android APK")]
        public static void BuildAndroid()
        {
            Setup();
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "net.wilbrown.summitrush");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.renderOutsideSafeArea = false;
            // Landscape, either way up.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Release/SummitRush-android.apk",
                target = BuildTarget.Android,
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
        }

        /// <summary>Writes the Visual Studio solution, leaving the editor preference as it was.</summary>
        public static void GenerateSolution()
        {
            string previous = CodeEditor.CurrentEditorInstallation;
            string devenv = Environment.GetCommandLineArgs().SkipWhile(a => a != "-devenv").Skip(1).First();
            try
            {
                CodeEditor.Editor.SetCodeEditor(devenv);
                CodeEditor.CurrentEditor.SyncAll();
            }
            finally
            {
                CodeEditor.Editor.SetCodeEditor(previous);
            }
        }

        public static void All()
        {
            Setup();
            GenerateSolution();
            Build();
        }
    }
}
