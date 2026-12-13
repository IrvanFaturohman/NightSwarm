using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NightSwarm.EditorTools
{
    /// <summary>
    /// Menu "Night Swarm": menyiapkan material, scene Main, player settings, dan build.
    /// Bisa dijalankan dari menu Editor atau dari command line (batch mode / unity CLI).
    /// </summary>
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Night Swarm/1. Setup Materials + Scene")]
        public static void SetupAll()
        {
            CreateMaterials();
            CreateScene();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[NightSwarm] Setup selesai.");
        }

        static void Mat(string name, string shader)
        {
            string path = $"Assets/Resources/Materials/{name}.mat";
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogError("[NightSwarm] shader tidak ditemukan: " + shader); return; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            EditorUtility.SetDirty(m);
        }

        public static void CreateMaterials()
        {
            Directory.CreateDirectory("Assets/Resources/Materials");
            Mat("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            Mat("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            Mat("SpriteFlash", "NightSwarm/SpriteFlash");
            Mat("SpriteAdditive", "NightSwarm/SpriteAdditive");
            AssetDatabase.SaveAssets();
        }

        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0, 0, -10);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.03f, 0.08f);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 32;
            ppc.refResolutionX = 640;
            ppc.refResolutionY = 360;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraFollow>();

            new GameObject("GameManager").AddComponent<GameManager>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[NightSwarm] Scene dibuat: " + ScenePath);
        }

        public static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Kelompok Night Swarm";
            PlayerSettings.productName = "Night Swarm";
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            // GitHub Pages tidak mengirim header Content-Encoding -> pakai gzip + decompression fallback
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        }

        [MenuItem("Night Swarm/2. Build WebGL")]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, Arg("-out", "../Builds/WebGL"));

        [MenuItem("Night Swarm/3. Build macOS")]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, Arg("-out", "../Builds/macOS/NightSwarm.app"));

        static string Arg(string name, string def)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return def;
        }

        static void Build(BuildTarget target, string output)
        {
            SetupAll();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = target,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[NightSwarm] Build {target}: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB -> {output}");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
