#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HimalayanRoadDrive.Editor
{
    /// <summary>
    /// Editor utility that generates a genuine Unity-serialized NH-5 scene with valid GUIDs
    /// and registers it in EditorBuildSettings.
    /// </summary>
    public static class HimalayanSceneBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = "Assets/Scenes/NH5_HimalayanDrive.unity";

        [MenuItem("Himalayan Road Drive/Build NH-5 Scene & Save")]
        public static void BuildAndSaveScene()
        {
            if (!Directory.Exists(SceneFolder))
                Directory.CreateDirectory(SceneFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Create directional dusk sunlight
            var sunGo = new GameObject("DirectionalSunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.62f, 0.30f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(14f, -38f, 0f);

            // Build static NH-5 mountain road world directly into the scene hierarchy
            var route = new RouteSpline();
            ProceduralWorldBuilder.Build(route);

            // Preview camera (reused automatically by CameraRigController at Play time)
            RouteSample start = route.SampleAtDistance(24f);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 1200f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = start.position - start.tangent * 18f + Vector3.up * 7.5f;
            camGo.transform.LookAt(start.position + start.tangent * 25f + Vector3.up * 1.5f);

            // Add GameBootstrap marker configured to reuse the baked scene world on Play
            var bootGo = new GameObject("GameBootstrap");
            var boot = bootGo.AddComponent<GameBootstrap>();
            boot.worldAlreadyBuiltInScene = true;

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.Refresh();

            Debug.Log("[HimalayanRoadDrive] Saved NH-5 scene to " + ScenePath + ". Press Play to drive!");
        }

        [MenuItem("Himalayan Road Drive/Switch Platform Info (Android/WebGL)")]
        public static void LogPlatformExportInfo()
        {
            Debug.Log(
                "[HimalayanRoadDrive] To export for Mobile or Browser:\n" +
                "1. Open File -> Build Profiles (or Build Settings).\n" +
                "2. Ensure Assets/Scenes/NH5_HimalayanDrive.unity is checked.\n" +
                "3. Select Android (Landscape) or WebGL and click Build.\n" +
                "Tip: On-screen touch controls are enabled by default in MobileTouchControls.cs."
            );
        }

        private static void RegisterSceneInBuildSettings(string path)
        {
            var scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(path, true)
            };
            EditorBuildSettings.scenes = scenes;
        }
    }
}
#endif
