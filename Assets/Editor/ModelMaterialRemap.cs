using UnityEditor;
using UnityEngine;

namespace Overload.EditorTools
{
    /// <summary>
    /// Assigns the shared URP materials in Assets/Art/Materials to every FBX under
    /// Assets/Art/Models by material name on import. No imported model keeps Blender's
    /// embedded default material. Create the materials first with
    /// Overload/Art/Create Art Materials (CreateMaterials.CreateAll).
    /// </summary>
    public class ModelMaterialRemap : AssetPostprocessor
    {
        public const string ModelsDir = "Assets/Art/Models/";
        public const string MaterialsDir = CreateMaterials.MaterialsDir + "/";
        private const string FallbackName = "MetalDark";

        /// <summary>Called by Unity for each embedded material while importing a model.</summary>
        private Material OnAssignMaterialModel(Material material, Renderer renderer)
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(ModelsDir))
            {
                return null;
            }

            string materialName = NormalizeName(material != null ? material.name : string.Empty);
            Material shared = string.IsNullOrEmpty(materialName)
                ? null
                : AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + materialName + ".mat");

            if (shared != null)
            {
                return shared;
            }

            Material fallback = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + FallbackName + ".mat");
            Debug.LogError("[Overload] ModelMaterialRemap: " + path + " uses material '" +
                           (material != null ? material.name : "null") + "' which has no asset in " +
                           MaterialsDir + ". " + (fallback != null
                               ? "Using " + FallbackName + " so the model never keeps a Blender material."
                               : "Run Overload/Art/Create Art Materials first."));
            return fallback;
        }

        private static string NormalizeName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            // Blender/FBX duplicate suffixes: "MetalDark.001", "MetalDark (Instance)".
            int parenthesis = name.IndexOf(" (Instance)", System.StringComparison.Ordinal);
            if (parenthesis >= 0)
            {
                name = name.Substring(0, parenthesis);
            }
            int dot = name.LastIndexOf('.');
            if (dot > 0 && dot < name.Length - 1 && name.Length - dot <= 5 && IsDigits(name, dot + 1))
            {
                name = name.Substring(0, dot);
            }
            return name.Trim();
        }

        private static bool IsDigits(string text, int start)
        {
            if (start >= text.Length)
            {
                return false;
            }
            for (int i = start; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                {
                    return false;
                }
            }
            return true;
        }
    }
}
