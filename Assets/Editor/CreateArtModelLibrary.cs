using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Overload.EditorTools
{
    /// <summary>
    /// Builds the runtime bridge between gameplay scripts and the modelled FBX files:
    ///  - cleans imported clip names (Rig|player_idle -> player_idle) and sets loop flags,
    ///  - creates one AnimatorController per animated character in Assets/Art/Animations,
    ///  - writes Assets/Resources/ArtModelLibrary.asset listing every model id, its FBX and controller.
    /// Re-run after importing or changing any model FBX. Safe to run repeatedly.
    /// </summary>
    public static class CreateArtModelLibrary
    {
        private const string ModelsDir = "Assets/Art/Models";
        private const string AnimationsDir = "Assets/Art/Animations";
        private const string ResourcesDir = "Assets/Resources";
        private const string LibraryPath = ResourcesDir + "/ArtModelLibrary.asset";
        private const string ReportPath = @"C:\Users\mohap\AppData\Local\Temp\opencode\art_model_library_report.json";

        private class ModelSpec
        {
            public string Id;
            public string Fbx;
            public bool Animated;
            // Clip-name prefix stripped for the Animator state name ("player_" -> idle); null keeps the clip name (fp_*).
            public string StatePrefix;
            public string[] LoopClips;
        }

        private static readonly ModelSpec[] Models =
        {
            new ModelSpec
            {
                Id = "Player", Fbx = "Player", Animated = true, StatePrefix = "player_",
                LoopClips = new[] { "player_idle", "player_run" }
            },
            new ModelSpec
            {
                // First-person arms + wrench; clip names are already the fp_* state names.
                Id = "PlayerFP", Fbx = "PlayerFP", Animated = true, StatePrefix = null,
                LoopClips = new[] { "fp_idle", "fp_run" }
            },
        };

        private static readonly HashSet<string> PreviewClips = new HashSet<string> { "__preview__Take 001" };

        public static void Run()
        {
            var sb = new StringBuilder();
            try
            {
                Directory.CreateDirectory(AnimationsDir);
                Directory.CreateDirectory(ResourcesDir);
                AssetDatabase.Refresh();

                ArtModelLibrary library = AssetDatabase.LoadAssetAtPath<ArtModelLibrary>(LibraryPath);
                if (library == null)
                {
                    library = ScriptableObject.CreateInstance<ArtModelLibrary>();
                    AssetDatabase.CreateAsset(library, LibraryPath);
                }
                var entries = new List<ArtModelEntry>();
                var modelRows = new List<string>();
                int errors = 0;

                foreach (ModelSpec spec in Models)
                {
                    string fbxPath = ModelsDir + "/" + spec.Fbx + ".fbx";
                    if (!File.Exists(fbxPath))
                    {
                        modelRows.Add("    {\"id\": \"" + spec.Id + "\", \"missing\": true}");
                        Debug.LogWarning("[ArtModelLibrary] missing " + fbxPath + ", skipping " + spec.Id);
                        continue;
                    }

                    AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
                    if (spec.Animated)
                    {
                        ConfigureClips(spec, fbxPath);
                    }

                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                    if (prefab == null)
                    {
                        Debug.LogError("[ArtModelLibrary] could not load prefab " + fbxPath);
                        errors++;
                        continue;
                    }

                    AnimatorController controller = null;
                    string clipsJson = "";
                    if (spec.Animated)
                    {
                        if (!BuildController(spec, fbxPath, out controller, out clipsJson, out string clipError))
                        {
                            Debug.LogError("[ArtModelLibrary] " + spec.Id + ": " + clipError);
                            errors++;
                        }
                    }

                    entries.Add(new ArtModelEntry { id = spec.Id, prefab = prefab, controller = controller });
                    modelRows.Add("    {\"id\": \"" + spec.Id + "\", \"fbx\": \"" + fbxPath + "\", \"animated\": " +
                                  (spec.Animated ? "true" : "false") + ", \"controller\": \"" +
                                  (controller != null ? AssetDatabase.GetAssetPath(controller) : "") + "\", \"clips\": [" +
                                  clipsJson + "]}");
                }

                library.models = entries.ToArray();
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssets();

                sb.AppendLine("{");
                sb.AppendLine("  \"library\": \"" + LibraryPath + "\",");
                sb.AppendLine("  \"entryCount\": " + entries.Count + ",");
                sb.AppendLine("  \"errors\": " + errors + ",");
                sb.AppendLine("  \"models\": [");
                sb.AppendLine(string.Join(",\n", modelRows));
                sb.AppendLine("  ]");
                sb.AppendLine("}");
                File.WriteAllText(ReportPath, sb.ToString());
                Debug.Log("ART_MODEL_LIBRARY_OK entries=" + entries.Count + " errors=" + errors + " -> " + ReportPath);
                if (errors > 0)
                {
                    EditorApplication.Exit(1);
                }
            }
            catch (Exception e)
            {
                File.WriteAllText(ReportPath, "{\"error\": \"" + Escape(e.ToString()) + "\"}");
                Debug.LogError("ART_MODEL_LIBRARY_FAIL " + e);
                EditorApplication.Exit(1);
            }
        }

        private static void ConfigureClips(ModelSpec spec, string fbxPath)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("ModelImporter missing for " + fbxPath);
            }
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }
            for (int i = 0; i < clips.Length; i++)
            {
                ModelImporterClipAnimation clip = clips[i];
                string clean = CleanClipName(clip.name, clip.takeName);
                clip.name = clean;
                bool loop = spec.LoopClips != null && spec.LoopClips.Contains(clean);
                clip.loopTime = loop;
                clip.loopPose = loop;
                clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
                clips[i] = clip;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static string CleanClipName(string clipName, string takeName)
        {
            string name = string.IsNullOrEmpty(clipName) ? takeName : clipName;
            int bar = name.LastIndexOf('|');
            if (bar >= 0)
            {
                name = name.Substring(bar + 1);
            }
            return name;
        }

        private static bool BuildController(ModelSpec spec, string fbxPath, out AnimatorController controller,
            out string clipsJson, out string error)
        {
            controller = null;
            clipsJson = "";
            error = null;
            List<AnimationClip> clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .Where(c => c != null && !c.name.StartsWith("__preview__"))
                .OrderBy(c => c.name, StringComparer.Ordinal)
                .ToList();
            if (clips.Count == 0)
            {
                error = "no animation clips found in " + fbxPath;
                return false;
            }

            string controllerPath = AnimationsDir + "/" + spec.Fbx + ".controller";
            AssetDatabase.DeleteAsset(controllerPath);
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            if (controller == null)
            {
                error = "could not create " + controllerPath;
                return false;
            }

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            var states = new List<string>();
            var rows = new List<string>();
            AnimatorState defaultState = null;
            foreach (AnimationClip clip in clips)
            {
                string stateName = StateName(spec, clip.name);
                if (states.Contains(stateName))
                {
                    error = "duplicate state name " + stateName + " from clip " + clip.name;
                    return false;
                }
                AnimatorState state = machine.AddState(stateName);
                state.motion = clip;
                state.writeDefaultValues = true;
                state.speed = 1f;
                states.Add(stateName);
                if (defaultState == null || stateName == "idle" || stateName == "fp_idle")
                {
                    if (stateName == "idle" || stateName == "fp_idle" || defaultState == null)
                    {
                        defaultState = stateName == "idle" || stateName == "fp_idle" ? state : defaultState;
                    }
                }
                rows.Add("{\"clip\": \"" + clip.name + "\", \"state\": \"" + stateName + "\", \"length\": " +
                         Inv(clip.length) + ", \"fps\": " + Inv(clip.frameRate) + ", \"loop\": " +
                         (clip.isLooping ? "true" : "false") + "}");
            }
            if (defaultState == null)
            {
                defaultState = machine.states[0].state;
            }
            machine.defaultState = defaultState;
            EditorUtility.SetDirty(controller);

            // Log which state is the default for the report.
            rows.Add("{\"defaultState\": \"" + defaultState.name + "\"}");
            clipsJson = string.Join(", ", rows);
            AssetDatabase.SaveAssets();
            return true;
        }

        private static string StateName(ModelSpec spec, string clipName)
        {
            if (!string.IsNullOrEmpty(spec.StatePrefix) && clipName.StartsWith(spec.StatePrefix))
            {
                return clipName.Substring(spec.StatePrefix.Length);
            }
            return clipName;
        }

        private static string Inv(float v)
        {
            return v.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string Escape(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
        }
    }
}
