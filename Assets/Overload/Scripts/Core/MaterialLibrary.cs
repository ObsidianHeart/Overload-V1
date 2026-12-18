using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    public class MaterialLibrary
    {
        public Material Metal;
        public Material DarkMetal;
        public Material Floor;
        public Material Wall;
        public Material Pillar;
        public Material CyanGlow;
        public Material OrangeGlow;
        public Material GreenGlow;
        public Material RedGlow;
        public Material WhiteGlow;
        public Material ShieldGlow;
        public Material ShieldBlueGlow;
        public Material YellowGlow;
        public Material PurpleGlow;
        public Material FxLit;
        public Material Additive;
        public Material ShieldBubble;
        public Material BufferAura;
        public Material PickupShieldGlow;
        public Material PickupYellowGlow;
        public Material PickupPurpleGlow;
        public Material PickupWhiteGlow;
        public Material ReactorGlow;
        public Material GateField;
        public Material CyanLine;
        public Material Hazard;

        public MaterialLibrary()
        {
            Metal = Lit("Metal", new Color(0.22f, 0.25f, 0.29f), 0.35f, 0.5f, Color.black);
            DarkMetal = Lit("Dark Metal", new Color(0.10f, 0.115f, 0.13f), 0.3f, 0.38f, Color.black);
            Wall = Lit("Wall", new Color(0.12f, 0.14f, 0.16f), 0.25f, 0.32f, Color.black);
            Pillar = Lit("Pillar", new Color(0.16f, 0.18f, 0.20f), 0.35f, 0.42f, Color.black);
            Floor = Lit("Floor", new Color(0.11f, 0.125f, 0.14f), 0.2f, 0.5f, Color.black);

            CyanGlow = Glow("Cyan Glow", GameColors.Cyan, 3.2f);
            OrangeGlow = Glow("Orange Glow", GameColors.Orange, 3.4f);
            GreenGlow = Glow("Green Glow", GameColors.Green, 3f);
            RedGlow = Glow("Red Glow", GameColors.Red, 3.6f);
            WhiteGlow = Glow("White Glow", Color.white, 3.2f);
            ShieldGlow = Glow("Shield Glow", new Color(0.2f, 0.7f, 1f), 2.4f);
            ShieldBlueGlow = Glow("Shield Blue Glow", GameColors.ShieldBlue, 3.2f);
            YellowGlow = Glow("Yellow Glow", GameColors.StunYellow, 3.2f);
            PurpleGlow = Glow("Purple Glow", GameColors.BufferPurple, 3.4f);
            ReactorGlow = Glow("Reactor Glow", new Color(0.1f, 0.85f, 1f), 4.5f);
            GateField = Glow("Gate Field", GameColors.Orange, 0.85f);
            CyanLine = Glow("Cyan Line", GameColors.Cyan, 0.8f);
            Hazard = Lit("Hazard", new Color(0.09f, 0.07f, 0.035f), 0.3f, 0.35f, GameColors.Hdr(GameColors.Orange, 0.5f));

            FxLit = Lit("FX Lit", Color.white, 0f, 0.1f, Color.white);
            Additive = AdditiveUnlit("Additive FX");

            // Soft alpha-blended shells for the shield bubble and buffer aura: they tint the robot
            // without washing it out to a white ball the way additive spheres do.
            ShieldBubble = TransparentUnlit("Shield Bubble", GameColors.ShieldBlue, 0.2f);
            BufferAura = TransparentUnlit("Buffer Aura", GameColors.BufferPurple, 0.1f);

            // Unlit HDR colours for pickup bodies so the small floating icons stay vivid at 14 m.
            PickupShieldGlow = UnlitHdr("Pickup Shield Blue", GameColors.ShieldBlue, 1.25f);
            PickupYellowGlow = UnlitHdr("Pickup Yellow", GameColors.StunYellow, 1.2f);
            PickupPurpleGlow = UnlitHdr("Pickup Purple", GameColors.BufferPurple, 1.3f);
            PickupWhiteGlow = UnlitHdr("Pickup White", new Color(0.88f, 0.95f, 1f), 1.6f);
        }

        private static Material UnlitHdr(string name, Color color, float intensity)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader)
            {
                name = name,
                enableInstancing = false,
                renderQueue = (int)RenderQueue.Geometry
            };
            Color hdr = GameColors.Hdr(color, intensity);
            hdr.a = 1f;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", hdr);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", hdr);
            }
            return material;
        }

        private static Material TransparentUnlit(string name, Color color, float alpha)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader)
            {
                name = name,
                enableInstancing = false,
                renderQueue = (int)RenderQueue.Transparent
            };

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
            }
            if (material.HasProperty("_Blend"))
            {
                material.SetFloat("_Blend", 0f);
            }
            if (material.HasProperty("_SrcBlend"))
            {
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            }
            if (material.HasProperty("_DstBlend"))
            {
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            }
            if (material.HasProperty("_ZWrite"))
            {
                material.SetFloat("_ZWrite", 0f);
            }
            if (material.HasProperty("_Cull"))
            {
                material.SetFloat("_Cull", (float)CullMode.Back);
            }

            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("ShadowCaster", false);
            Color tinted = new Color(color.r, color.g, color.b, alpha);
            material.SetColor("_BaseColor", tinted);
            material.SetColor("_Color", tinted);
            return material;
        }

        private static Material Lit(string name, Color baseColor, float metallic, float smoothness, Color emission)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/SimpleLit");
            }
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader)
            {
                name = name,
                enableInstancing = true
            };

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", baseColor);
            }
            material.SetColor("_Color", baseColor);

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }
            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", smoothness);
            }

            if (emission.maxColorComponent > 0.001f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            return material;
        }

        private static Material Glow(string name, Color color, float intensity)
        {
            return Lit(name, GameColors.Hdr(color, 0.12f), 0.1f, 0.72f, GameColors.Hdr(color, intensity));
        }

        private static Material AdditiveUnlit(string name)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader)
            {
                name = name,
                enableInstancing = false,
                renderQueue = (int)RenderQueue.Transparent
            };

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
            }
            if (material.HasProperty("_Blend"))
            {
                material.SetFloat("_Blend", 2f);
            }
            if (material.HasProperty("_SrcBlend"))
            {
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            }
            if (material.HasProperty("_DstBlend"))
            {
                material.SetFloat("_DstBlend", (float)BlendMode.One);
            }
            if (material.HasProperty("_ZWrite"))
            {
                material.SetFloat("_ZWrite", 0f);
            }
            if (material.HasProperty("_Cull"))
            {
                material.SetFloat("_Cull", (float)CullMode.Off);
            }

            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.SetColor("_BaseColor", Color.white);

            return material;
        }

        public Texture2D CreateGridTexture(int size, int cells, Color baseColor, Color lineColor, Color accent)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Arena Floor Grid",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };

            var pixels = new Color32[size * size];
            int cellSize = size / cells;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int cx = x % cellSize;
                    int cy = y % cellSize;
                    bool line = cx < 2 || cy < 2;
                    bool major = (x % (cellSize * 2)) < 2 || (y % (cellSize * 2)) < 2;
                    Color c = baseColor;
                    if (line)
                    {
                        c = major ? accent : lineColor;
                    }
                    else
                    {
                        float n = Mathf.PerlinNoise(x * 0.11f, y * 0.11f);
                        c *= 0.82f + n * 0.32f;
                    }
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }
    }
}
