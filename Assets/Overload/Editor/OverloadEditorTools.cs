using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
#pragma warning disable 618

namespace Overload.EditorTools
{
    /// <summary>
    /// Editor conveniences for the Overload prototype: scene setup, baked arena preview, validation
    /// and builds.
    /// </summary>
    public static class OverloadEditorTools
    {
        private const string ScenePath = "Assets/Scenes/Overload.unity";
        private const string PreviewScenePath = "Assets/Scenes/Overload_Preview.unity";
        private const string GeneratedDir = "Assets/Overload/Generated";
        private const string PreviewLightmapDir = "Assets/Scenes/Overload_Preview";

        [MenuItem("Overload/Open Game Scene (Play This)", false, 1)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Overload", "Scene not found: " + ScenePath, "OK");
                return;
            }
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(ScenePath);
            Selection.activeGameObject = GameObject.Find("Game Bootstrap");
            Debug.Log("[Overload] Game scene opened. Press Play to start the game.");
        }

        [MenuItem("Overload/Open Baked Arena Preview Scene", false, 2)]
        public static void OpenPreviewScene()
        {
            if (!File.Exists(PreviewScenePath))
            {
                BakeArenaPreview();
            }
            if (!File.Exists(PreviewScenePath))
            {
                EditorUtility.DisplayDialog("Overload", "Preview scene not found: " + PreviewScenePath, "OK");
                return;
            }
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(PreviewScenePath);
            Debug.Log("[Overload] Baked arena preview scene opened (static showcase, not the playable scene).");
        }

        [MenuItem("Overload/Add Scene To Build Settings", false, 5)]
        public static void AddSceneToBuild()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(scene => scene.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Overload] Scene added to build settings at index 0.");
        }

        // ------------------------------------------------------------------ baked preview
        /// <summary>
        /// Builds a static, saved scene containing the arena geometry, lighting and post-processing
        /// so the prototype can be inspected in the Editor without pressing Play, then bakes
        /// lighting with the Progressive CPU lightmapper. Safe to call from batch mode.
        /// </summary>
        [MenuItem("Overload/Bake Arena Preview Scene (Baked Lighting)", false, 10)]
        public static void BakeArenaPreview()
        {
            BuildArenaPreviewScene(true);
        }

        [MenuItem("Overload/Rebuild Arena Preview Scene (No Lightmap Bake)", false, 11)]
        public static void RebuildArenaPreviewScene()
        {
            BuildArenaPreviewScene(false);
        }

        [MenuItem("Overload/Capture Baked Preview Screenshot", false, 12)]
        public static void CapturePreviewScreenshot()
        {
            if (!File.Exists(PreviewScenePath))
            {
                Debug.LogWarning("[Overload] Preview scene missing; run Bake Arena Preview first.");
                return;
            }
            const int width = 1600;
            const int height = 900;
            EditorSceneManager.OpenScene(PreviewScenePath, OpenSceneMode.Single);
            Camera camera = Camera.main;
            if (camera == null)
            {
                Debug.LogWarning("[Overload] Preview scene has no Main Camera.");
                return;
            }

            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            target.antiAliasing = 1;
            RenderTexture previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            camera.targetTexture = previous;
            RenderTexture.active = null;
            target.Release();

            string directory = "Assets/Overload/Docs/Preview";
            if (!AssetDatabase.IsValidFolder("Assets/Overload/Docs"))
            {
                AssetDatabase.CreateFolder("Assets/Overload", "Docs");
            }
            if (!AssetDatabase.IsValidFolder(directory))
            {
                AssetDatabase.CreateFolder("Assets/Overload/Docs", "Preview");
            }
            string path = directory + "/arena_preview_baked.png";
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
            AssetDatabase.ImportAsset(path);
            Debug.Log("[Overload] Baked preview screenshot written: " + path);
        }

        private static void BuildArenaPreviewScene(bool bakeLighting)
        {
            try
            {
                if (AssetDatabase.IsValidFolder(GeneratedDir))
                {
                    AssetDatabase.DeleteAsset(GeneratedDir);
                }
                if (AssetDatabase.IsValidFolder(PreviewLightmapDir))
                {
                    AssetDatabase.DeleteAsset(PreviewLightmapDir);
                }
                AssetDatabase.CreateFolder("Assets/Overload", "Generated");
                AssetDatabase.CreateFolder(GeneratedDir, "Materials");

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                // Camera framed like the title screen view of the arena.
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
                camera.fieldOfView = GameConfig.CameraFov;
                camera.nearClipPlane = 0.25f;
                camera.farClipPlane = 120f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.006f, 0.012f, 0.018f);
                camera.allowHDR = true;
                float angle = 232f * Mathf.Deg2Rad;
                cameraObject.transform.position = new Vector3(Mathf.Cos(angle) * 21f, 12.5f, Mathf.Sin(angle) * 21f);
                cameraObject.transform.LookAt(new Vector3(0f, 2.5f, 2f));
                var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
                cameraData.renderPostProcessing = true;

                // Static arena geometry, built by the same code the runtime uses.
                var mats = new MaterialLibrary();
                ArenaBuilder.Build(mats, null, null);

                // The preview scene is viewed in the Editor (no runtime post exposure warm-up),
                // so lift ambient/fill slightly for a readable baked showcase.
                RenderSettings.ambientLight = new Color(0.16f, 0.20f, 0.25f);
                RenderSettings.fogStartDistance = 46f;
                RenderSettings.fogEndDistance = 110f;

                // Persist every generated material, texture and mesh as an asset so the scene
                // references real files instead of scene-embedded objects.
                SaveGeneratedAssets();

                // Mark opaque lit geometry as lightmapped static.
                int staticCount = 0;
                var renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                for (int i = 0; i < renderers.Length; i++)
                {
                    MeshRenderer renderer = renderers[i];
                    Material material = renderer.sharedMaterial;
                    if (material == null || material.renderQueue >= 2500 || renderer.GetComponent<LineRenderer>() != null)
                    {
                        continue;
                    }
                    if (!material.shader.name.Contains("Lit"))
                    {
                        continue;
                    }
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                        GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) |
                        StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
                    renderer.receiveGI = ReceiveGI.Lightmaps;
                    staticCount++;
                }

                int emissiveCount = 0;
                foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
                {
                    if (AssetDatabase.Contains(material) && material.HasProperty("_EmissionColor") &&
                        material.IsKeywordEnabled("_EMISSION") &&
                        material.GetColor("_EmissionColor").maxColorComponent > 0.05f)
                    {
                        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                        EditorUtility.SetDirty(material);
                        emissiveCount++;
                    }
                }

                Light directional = null;
                Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i].type == LightType.Directional)
                    {
                        directional = lights[i];
                        break;
                    }
                }
                if (directional != null)
                {
                    directional.lightmapBakeType = LightmapBakeType.Mixed;
                    directional.intensity = 2.4f;
                }

                var settings = new LightingSettings
                {
                    name = "Arena Preview Lighting",
                    lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                    bakedGI = true,
                    realtimeGI = false,
                    mixedBakeMode = MixedLightingMode.IndirectOnly,
                    lightmapResolution = 10f,
                    lightmapPadding = 4,
                    lightmapMaxSize = 1024,
                    directSampleCount = 16,
                    indirectSampleCount = 64,
                    environmentSampleCount = 16,
                    maxBounces = 2,
                    ao = true,
                    aoMaxDistance = 1.6f,
                    filteringMode = LightingSettings.FilterMode.Auto
                };
                AssetDatabase.CreateAsset(settings, GeneratedDir + "/ArenaPreviewLighting.lighting");
                Lightmapping.lightingSettings = settings;

                EditorSceneManager.SaveScene(scene, PreviewScenePath);

                bool baked = false;
                if (bakeLighting)
                {
                    try
                    {
                        Debug.Log("[Overload] Lightmap bake started (Progressive CPU)...");
                        baked = Lightmapping.Bake();
                        Debug.Log("[Overload] Lightmap bake finished. Success=" + baked);
                    }
                    catch (Exception bakeException)
                    {
                        Debug.LogWarning("[Overload] Lightmap bake threw: " + bakeException.Message);
                        baked = false;
                    }
                }

                EditorSceneManager.SaveScene(scene, PreviewScenePath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log("[Overload] Arena preview saved: " + PreviewScenePath +
                          " | static GI objects=" + staticCount +
                          " | emissive GI materials=" + emissiveCount +
                          " | lightmaps baked=" + baked);

                if (baked)
                {
                    CapturePreviewScreenshot();
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("[Overload] BakeArenaPreview failed: " + exception);
            }
        }

        private static void SaveGeneratedAssets()
        {
            // Meshes (octagon floor) first, so materials/renderers point at the saved asset.
            MeshFilter[] meshFilters = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            foreach (MeshFilter filter in meshFilters)
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null || AssetDatabase.Contains(mesh))
                {
                    continue;
                }
                try
                {
                    Vector2[] uv2 = mesh.uv2;
                    if (uv2 == null || uv2.Length != mesh.vertexCount)
                    {
                        Unwrapping.GenerateSecondaryUVSet(mesh);
                    }
                }
                catch (Exception)
                {
                    // Lightmapper generates UVs for built-in meshes on demand.
                }
                string meshPath = GeneratedDir + "/" + SanitizeFile(mesh.name) + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) == null)
                {
                    AssetDatabase.CreateAsset(mesh, meshPath);
                }
            }

            // Textures referenced by materials.
            var saved = new HashSet<Material>();
            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            foreach (Renderer renderer in renderers)
            {
                Material material = renderer.sharedMaterial;
                if (material == null || !saved.Add(material))
                {
                    continue;
                }
                Shader shader = material.shader;
                if (shader != null && shader.name.Contains("Lit") && material.HasProperty("_BaseMap"))
                {
                    Texture texture = material.GetTexture("_BaseMap");
                    if (texture != null && !AssetDatabase.Contains(texture))
                    {
                        string texturePath = GeneratedDir + "/" + SanitizeFile(texture.name) + ".asset";
                        AssetDatabase.CreateAsset(texture, texturePath);
                    }
                }
            }

            // Materials, numbered to avoid collisions between per-line instances.
            saved.Clear();
            int index = 0;
            foreach (Renderer renderer in renderers)
            {
                Material material = renderer.sharedMaterial;
                if (material == null || !saved.Add(material))
                {
                    continue;
                }
                if (AssetDatabase.Contains(material))
                {
                    continue;
                }
                string materialPath = GeneratedDir + "/Materials/" + SanitizeFile(material.name) + "_" +
                                      index.ToString("00") + ".mat";
                index++;
                AssetDatabase.CreateAsset(material, materialPath);
            }
        }

        private static string SanitizeFile(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "asset";
            }
            char[] chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-' && chars[i] != '_')
                {
                    chars[i] = '_';
                }
            }
            return new string(chars);
        }

        // ------------------------------------------------------------------ builds
        [MenuItem("Overload/Build Windows Prototype", false, 20)]
        public static void BuildWindows()
        {
            Build("Builds/Windows/Overload.exe", BuildTarget.StandaloneWindows64);
        }

        [MenuItem("Overload/Build WebGL Prototype (itch.io)", false, 21)]
        public static void BuildWebGL()
        {
            Build("Builds/WebGL", BuildTarget.WebGL);
        }

        [MenuItem("Overload/Apply Prototype Player Settings", false, 40)]
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Overload Prototype";
            PlayerSettings.productName = "Overload";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Medium);
            Debug.Log("[Overload] Prototype player settings applied.");
        }

        [MenuItem("Overload/Validate Prototype Setup", false, 41)]
        public static void Validate()
        {
            bool ok = true;
            ok &= Check(File.Exists(ScenePath), "Game scene exists");
            ok &= Check(File.Exists("Assets/Overload/Scripts/Core/GameBootstrap.cs"), "Bootstrap script exists");
            ok &= Check(File.Exists("Assets/Overload/Resources/Fonts/Orbitron.ttf"), "Orbitron font imported");
            ok &= Check(File.Exists("Assets/Overload/Resources/Fonts/Rajdhani-SemiBold.ttf"), "Rajdhani font imported");
            ok &= Check(Shader.Find("Universal Render Pipeline/Lit") != null, "URP Lit shader available");
            ok &= Check(Shader.Find("Universal Render Pipeline/Particles/Unlit") != null,
                "URP Particles/Unlit shader available");

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            bool sceneInBuild = false;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == ScenePath && scenes[i].enabled)
                {
                    sceneInBuild = true;
                }
            }
            ok &= Check(sceneInBuild, "Game scene enabled in build settings");

            Debug.Log(ok
                ? "[Overload] Setup validation passed."
                : "[Overload] Setup validation found problems (see above).");
        }

        private static bool Check(bool condition, string label)
        {
            if (condition)
            {
                Debug.Log("[Overload] OK: " + label);
            }
            else
            {
                Debug.LogError("[Overload] FAILED: " + label);
            }
            return condition;
        }

        private static void Build(string output, BuildTarget target)
        {
            ApplyPlayerSettings();
            AddSceneToBuild();

            string directory = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = target,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Overload] Build succeeded: " + output + " (" +
                          (report.summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB)");
                EditorUtility.RevealInFinder(output);
            }
            else
            {
                Debug.LogError("[Overload] Build failed: " + report.summary.result + " — " +
                               report.summary.totalErrors + " errors");
            }
        }
    }
}
