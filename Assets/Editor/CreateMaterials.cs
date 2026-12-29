using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overload.EditorTools
{
    /// <summary>
    /// Creates or updates the shared art materials in Assets/Art/Materials (URP Lit,
    /// GPU instancing on, SRP Batcher compatible, no image textures). Values come from
    /// the "Unity materials" table in ArtSource/art-spec.md, which wins over the Blender
    /// preview colours.
    /// </summary>
    public static class CreateMaterials
    {
        public const string MaterialsDir = "Assets/Art/Materials";
        public const string LitShaderName = "Universal Render Pipeline/Lit";
        public const string LitShaderPath = "Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader";

        private const float TransparentQueue = 3000f;
        private const float OpaqueQueue = 2000f;

        private struct MaterialSpec
        {
            public string Name;
            public string BaseHex;
            public float Metallic;
            public float Smoothness;
            public string EmissionHex;
            public float EmissionStrength; // 0 = no emission
            public float Alpha;            // 1 = opaque
            public string Note;

            public MaterialSpec(string name, string baseHex, float metallic, float smoothness,
                string emissionHex = null, float emissionStrength = 0f, float alpha = 1f, string note = "")
            {
                Name = name;
                BaseHex = baseHex;
                Metallic = metallic;
                Smoothness = smoothness;
                EmissionHex = emissionHex;
                EmissionStrength = emissionStrength;
                Alpha = alpha;
                Note = note;
            }
        }

        // Art spec, "Unity materials" table (hex values are sRGB, converted to linear below).
        private static readonly MaterialSpec[] Specs =
        {
            new MaterialSpec("MetalDark", "2B2F38", 0.30f, 0.35f, note: "Joints, frames, walls"),
            new MaterialSpec("MetalMid", "4A5160", 0.30f, 0.40f, note: "Trim, props"),
            new MaterialSpec("Floor", "1E222B", 0.00f, 0.15f, note: "Arena floor; low smoothness avoids a wide pale sheen"),
            new MaterialSpec("PlayerShell", "E8EDF2", 0.00f, 0.50f, note: "Player body"),
            new MaterialSpec("EnemyShell", "7A3B33", 0.10f, 0.40f, note: "Enemy bodies"),
            new MaterialSpec("BossShell", "3B2F45", 0.20f, 0.40f, note: "Core Warden"),
            new MaterialSpec("Cyan", "27E0FF", 0.00f, 0.20f, "27E0FF", 2.5f, note: "Player and station power"),
            new MaterialSpec("Orange", "FF8A1E", 0.00f, 0.20f, "FF8A1E", 2.5f, note: "Danger only: enemy eyes and warning cues"),
            new MaterialSpec("Green", "4CFF7A", 0.00f, 0.20f, "4CFF7A", 2.0f, note: "Health"),
            new MaterialSpec("Hazard", "F2C230", 0.00f, 0.30f, note: "Gate stripes (non-emissive)"),
            new MaterialSpec("PickupBlue", "3D7BFF", 0.00f, 0.30f, "3D7BFF", 2.5f, note: "Shield pickup"),
            new MaterialSpec("PickupYellow", "FFD23D", 0.00f, 0.30f, "FFD23D", 2.5f, note: "Stun grenade pickup"),
            new MaterialSpec("PickupPurple", "A855FF", 0.00f, 0.30f, "A855FF", 2.5f, note: "Buffer pickup"),
            new MaterialSpec("ShieldBubble", "3D7BFF", 0.00f, 0.80f, "3D7BFF", 1.5f, 0.25f,
                "Transparent, alpha 25%, no depth write; fresnel rim added in Unity"),
            new MaterialSpec("BossCore_Phase2", "FF8A1E", 0.00f, 0.20f, "FF8A1E", 4.0f,
                note: "Swapped onto the Core Warden chest core in phase 2"),
        };

        public static int MaterialCount { get { return Specs.Length; } }

        [MenuItem("Overload/Art/Create Art Materials (URP Lit)", false, 100)]
        public static void CreateAll()
        {
            Shader shader = FindLitShader();
            if (!AssetDatabase.IsValidFolder(MaterialsDir))
            {
                string parent = Path.GetDirectoryName(MaterialsDir).Replace('\\', '/');
                string leaf = Path.GetFileName(MaterialsDir);
                if (!AssetDatabase.IsValidFolder(parent))
                {
                    Directory.CreateDirectory(parent);
                }
                AssetDatabase.CreateFolder(parent, leaf);
            }

            int created = 0;
            int updated = 0;
            foreach (MaterialSpec spec in Specs)
            {
                string path = MaterialsDir + "/" + spec.Name + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    mat.name = spec.Name;
                    AssetDatabase.CreateAsset(mat, path);
                    created++;
                }
                else
                {
                    if (mat.shader != shader)
                    {
                        mat.shader = shader;
                    }
                    updated++;
                }

                Apply(mat, spec);
                EditorUtility.SetDirty(mat);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Overload] Art materials ready in " + MaterialsDir + ": " + created + " created, " +
                      updated + " updated, " + Specs.Length + " total.");
        }

        public static Shader FindLitShader()
        {
            Shader shader = Shader.Find(LitShaderName);
            if (shader == null)
            {
                shader = AssetDatabase.LoadAssetAtPath<Shader>(LitShaderPath);
            }
            if (shader == null)
            {
                throw new System.InvalidOperationException("URP Lit shader not found (" + LitShaderName + ").");
            }
            return shader;
        }

        public static Material Load(string materialName)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/" + materialName + ".mat");
        }

        private static void Apply(Material mat, MaterialSpec spec)
        {
            Color baseSrgb = ParseHex(spec.BaseHex);
            Color baseLinear = baseSrgb.linear;
            baseLinear.a = spec.Alpha;

            mat.enableInstancing = true;
            mat.doubleSidedGI = false;

            SetColor(mat, "_BaseColor", baseLinear);
            SetColor(mat, "_Color", baseLinear);
            SetFloat(mat, "_Metallic", spec.Metallic);
            SetFloat(mat, "_Smoothness", spec.Smoothness);
            SetFloat(mat, "_Glossiness", spec.Smoothness);
            SetFloat(mat, "_WorkflowMode", 1f); // metallic workflow
            SetFloat(mat, "_ReceiveShadows", 1f);

            // No image textures on art materials: keep every texture map slot empty.
            ClearTexture(mat, "_BaseMap");
            ClearTexture(mat, "_MainTex");
            ClearTexture(mat, "_MetallicGlossMap");
            ClearTexture(mat, "_BumpMap");
            ClearTexture(mat, "_EmissionMap");
            ClearTexture(mat, "_OcclusionMap");
            SetFloat(mat, "_BumpScale", 0f);
            SetFloat(mat, "_OcclusionStrength", 0f);

            bool transparent = spec.Alpha < 0.999f;
            if (transparent)
            {
                // URP Lit transparent surface, alpha blending, no depth write.
                SetFloat(mat, "_Surface", 1f);
                SetFloat(mat, "_Blend", 0f);
                SetFloat(mat, "_SrcBlend", (float)BlendMode.SrcAlpha);
                SetFloat(mat, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                SetFloat(mat, "_SrcBlendAlpha", (float)BlendMode.One);
                SetFloat(mat, "_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                SetFloat(mat, "_ZWrite", 0f);
                SetFloat(mat, "_Cull", (float)CullMode.Back);
                SetFloat(mat, "_AlphaClip", 0f);
                SetFloat(mat, "_BlendModePreserveSpecular", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.SetShaderPassEnabled("ShadowCaster", false);
                mat.renderQueue = (int)TransparentQueue;
            }
            else
            {
                SetFloat(mat, "_Surface", 0f);
                SetFloat(mat, "_Blend", 0f);
                SetFloat(mat, "_SrcBlend", (float)BlendMode.One);
                SetFloat(mat, "_DstBlend", (float)BlendMode.Zero);
                SetFloat(mat, "_SrcBlendAlpha", (float)BlendMode.One);
                SetFloat(mat, "_DstBlendAlpha", (float)BlendMode.Zero);
                SetFloat(mat, "_ZWrite", 1f);
                SetFloat(mat, "_Cull", (float)CullMode.Back);
                SetFloat(mat, "_AlphaClip", 0f);
                SetFloat(mat, "_BlendModePreserveSpecular", 1f);
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
                mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                mat.SetShaderPassEnabled("ShadowCaster", true);
                mat.renderQueue = (int)OpaqueQueue;
            }

            if (spec.EmissionStrength > 0f && !string.IsNullOrEmpty(spec.EmissionHex))
            {
                Color emission = ParseHex(spec.EmissionHex).linear * spec.EmissionStrength;
                emission.a = 1f;
                SetColor(mat, "_EmissionColor", emission);
                mat.EnableKeyword("_EMISSION");
                SetFloat(mat, "_EmissionEnabled", 1f);
                // URP's ShaderGUI validation keeps _EMISSION on only while an emissive GI flag is set.
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                SetColor(mat, "_EmissionColor", Color.black);
                mat.DisableKeyword("_EMISSION");
                SetFloat(mat, "_EmissionEnabled", 0f);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
        }

        private static Color ParseHex(string hex)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString("#" + hex, out color))
            {
                throw new System.ArgumentException("Invalid colour hex: " + hex);
            }
            return color;
        }

        private static void SetColor(Material mat, string property, Color value)
        {
            if (mat.HasProperty(property))
            {
                mat.SetColor(property, value);
            }
        }

        private static void SetFloat(Material mat, string property, float value)
        {
            if (mat.HasProperty(property))
            {
                mat.SetFloat(property, value);
            }
        }

        private static void ClearTexture(Material mat, string property)
        {
            if (mat.HasProperty(property))
            {
                mat.SetTexture(property, null);
            }
        }
    }
}
