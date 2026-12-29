using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Overload
{
    public static class ArenaBuilder
    {
        public static Arena Build(MaterialLibrary mats, FxManager fx, AudioManager audio)
        {
            var root = new GameObject("Arena");
            var arena = root.AddComponent<Arena>();
            arena.Initialize();

            BuildFloor(root.transform, arena, mats);
            var gates = new List<SpawnGate>(4);
            BuildWalls(root.transform, mats, fx, audio, gates);
            BuildPillars(root.transform, arena, mats);
            BuildReactor(root.transform, arena, mats);
            BuildProps(root.transform, mats);
            BuildLighting(root.transform, mats);

            arena.Gates = gates.ToArray();
            arena.Initialize();
            SetupPostFx();
            SetupEnvironment();

            return arena;
        }

        private static void BuildFloor(Transform root, Arena arena, MaterialLibrary mats)
        {
            var floor = new GameObject("Floor");
            floor.transform.SetParent(root, false);

            Mesh mesh = PrimitiveFactory.CreateOctagonMesh(GameConfig.ArenaRadius, 1f);
            var filter = floor.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = floor.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mats.Floor;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;

            // A thick box collider is used instead of a mesh collider: one-sided floor meshes let
            // the CharacterController sweep straight through when face winding flips.
            var collider = floor.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, -0.5f, 0f);
            collider.size = new Vector3(GameConfig.ArenaRadius * 2.6f, 1f, GameConfig.ArenaRadius * 2.6f);

            var grid = mats.CreateGridTexture(512, 16,
                new Color(0.085f, 0.10f, 0.115f),
                new Color(0.15f, 0.175f, 0.195f),
                new Color(0.05f, 0.32f, 0.38f));
            mats.Floor.SetTexture("_BaseMap", grid);
            mats.Floor.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
            mats.Floor.SetColor("_BaseColor", Color.white);

            if (mats.Floor.HasProperty("_EmissionMap"))
            {
                mats.Floor.EnableKeyword("_EMISSION");
                mats.Floor.SetTexture("_EmissionMap", grid);
                mats.Floor.SetColor("_EmissionColor", new Color(0.30f, 0.85f, 1f) * 0.6f);
            }

            var lines = new GameObject("Floor Lines");
            lines.transform.SetParent(root, false);

            var borderHost = new GameObject("Arena Border");
            borderHost.transform.SetParent(lines.transform, false);
            var border = PrimitiveFactory.Line(borderHost, mats.Additive, 0.08f, true);
            PrimitiveFactory.SetCircle(border, Vector3.up * 0.03f, GameConfig.ArenaApothem - 0.25f, 72);
            border.startColor = GameColors.Alpha(GameColors.Cyan, 0.5f);
            border.endColor = GameColors.Alpha(GameColors.Cyan, 0.5f);

            var ringHost = new GameObject("Center Ring");
            ringHost.transform.SetParent(lines.transform, false);
            var centerRing = PrimitiveFactory.Line(ringHost, mats.Additive, 0.05f, true);
            PrimitiveFactory.SetCircle(centerRing, Vector3.up * 0.03f, 2.9f, 64);
            centerRing.startColor = GameColors.Alpha(GameColors.Cyan, 0.28f);
            centerRing.endColor = GameColors.Alpha(GameColors.Cyan, 0.28f);

            var pad = PrimitiveFactory.Cylinder(root, "Center Pad", new Vector3(0f, 0.015f, 0f), 2.9f, 0.03f,
                mats.DarkMetal);
            pad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildWalls(Transform root, MaterialLibrary mats, FxManager fx, AudioManager audio,
            List<SpawnGate> gates)
        {
            const float wallRadius = 15.9f;
            const float gateGap = 3.2f;
            var verts = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Deg2Rad * (22.5f + i * 45f);
                verts[i] = new Vector3(Mathf.Cos(a) * wallRadius, 0f, Mathf.Sin(a) * wallRadius);
            }

            for (int i = 0; i < 8; i++)
            {
                Vector3 p0 = verts[i];
                Vector3 p1 = verts[(i + 1) % 8];
                Vector3 mid = (p0 + p1) * 0.5f;
                Vector3 edge = p1 - p0;
                float length = edge.magnitude;
                Vector3 along = edge.normalized;
                Vector3 normal = mid.normalized;

                bool north = normal.z > 0.9f;
                bool south = normal.z < -0.9f;
                bool east = normal.x > 0.9f;
                bool west = normal.x < -0.9f;
                bool gate = north || south || east || west;

                float height = north ? 6.2f : south ? 1.35f : 3.7f;
                Quaternion rotation = Quaternion.LookRotation(normal, Vector3.up);

                if (gate)
                {
                    float sideLength = (length - gateGap) * 0.5f;
                    float offset = (length + gateGap) * 0.25f;
                    AddWallPiece(root, mats, mid + along * offset, sideLength, height, rotation);
                    AddWallPiece(root, mats, mid - along * offset, sideLength, height, rotation);

                    if (height > 3.5f)
                    {
                        var lintel = PrimitiveFactory.Box(root, "Gate Lintel",
                            mid + Vector3.up * (3.5f + (height - 3.5f) * 0.5f),
                            new Vector3(gateGap + 0.2f, height - 3.5f, 0.6f), mats.Wall, true);
                        lintel.transform.rotation = rotation;
                        AddTopStrip(root, mats, mid, height, gateGap + 0.2f, rotation);
                    }

                    var gateObject = new GameObject("Spawn Gate");
                    gateObject.transform.SetParent(root, false);
                    gateObject.transform.position = mid;
                    gateObject.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up);

                    var strips = new List<Renderer>();
                    var metal = mats.Metal;

                    AddGatePart(gateObject.transform, "Post L", new Vector3(-gateGap * 0.5f, 1.7f, 0f),
                        new Vector3(0.28f, 3.4f, 0.45f), metal);
                    AddGatePart(gateObject.transform, "Post R", new Vector3(gateGap * 0.5f, 1.7f, 0f),
                        new Vector3(0.28f, 3.4f, 0.45f), metal);
                    AddGatePart(gateObject.transform, "Beam", new Vector3(0f, 3.35f, 0f),
                        new Vector3(gateGap + 0.5f, 0.35f, 0.45f), metal);

                    strips.Add(AddGateStrip(gateObject.transform, "Strip L", new Vector3(-gateGap * 0.5f, 1.65f, -0.24f),
                        new Vector3(0.07f, 2.7f, 0.06f), mats));
                    strips.Add(AddGateStrip(gateObject.transform, "Strip R", new Vector3(gateGap * 0.5f, 1.65f, -0.24f),
                        new Vector3(0.07f, 2.7f, 0.06f), mats));
                    strips.Add(AddGateStrip(gateObject.transform, "Strip Top", new Vector3(0f, 3.3f, -0.24f),
                        new Vector3(gateGap - 0.2f, 0.07f, 0.06f), mats));

                    var field = PrimitiveFactory.Box(gateObject.transform, "Gate Field",
                        new Vector3(0f, 1.65f, 0f), new Vector3(gateGap - 0.3f, 3.05f, 0.06f), mats.GateField);
                    field.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    strips.Add(field.GetComponent<Renderer>());

                    var lightObject = new GameObject("Gate Light");
                    lightObject.transform.SetParent(gateObject.transform, false);
                    lightObject.transform.localPosition = new Vector3(0f, 2.1f, -0.7f);
                    var gateLight = lightObject.AddComponent<Light>();
                    gateLight.type = LightType.Point;
                    gateLight.color = GameColors.Orange;
                    gateLight.range = 10f;
                    gateLight.intensity = 0f;
                    gateLight.shadows = LightShadows.None;

                    var spawnPoint = new GameObject("Spawn Point");
                    spawnPoint.transform.SetParent(gateObject.transform, false);
                    spawnPoint.transform.localPosition = new Vector3(0f, 0f, 1.9f);

                    var spawnGate = gateObject.AddComponent<SpawnGate>();
                    spawnGate.Strips = strips.ToArray();
                    spawnGate.GateLight = gateLight;
                    spawnGate.SpawnPoint = spawnPoint.transform;
                    spawnGate.Initialize(fx, audio);
                    gates.Add(spawnGate);

                    for (int s = 0; s < 3; s++)
                    {
                        var hazard = PrimitiveFactory.Box(gateObject.transform, "Hazard Stripe",
                            new Vector3(0f, 0.025f, 1.2f + s * 0.42f),
                            new Vector3(gateGap - 0.4f, 0.02f, 0.14f), mats.Hazard);
                        hazard.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
                else
                {
                    AddWallPiece(root, mats, mid, length, height, rotation);
                }
            }
        }

        private static void AddWallPiece(Transform root, MaterialLibrary mats, Vector3 position, float length,
            float height, Quaternion rotation)
        {
            var wall = PrimitiveFactory.Box(root, "Wall Segment", position + Vector3.up * (height * 0.5f),
                new Vector3(length, height, 0.6f), mats.Wall, true);
            wall.transform.rotation = rotation;
            AddTopStrip(root, mats, position, height, length, rotation);
        }

        private static void AddTopStrip(Transform root, MaterialLibrary mats, Vector3 wallCenter, float topY,
            float width, Quaternion rotation)
        {
            var strip = PrimitiveFactory.Box(root, "Top Strip",
                wallCenter + Vector3.up * (topY + 0.02f),
                new Vector3(width * 0.96f, 0.08f, 0.7f), mats.CyanLine);
            strip.transform.rotation = rotation;
            strip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject AddGatePart(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            return PrimitiveFactory.Box(parent, name, pos, size, mat);
        }

        private static Renderer AddGateStrip(Transform parent, string name, Vector3 pos, Vector3 size,
            MaterialLibrary mats)
        {
            var strip = PrimitiveFactory.Box(parent, name, pos, size, mats.OrangeGlow);
            strip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return strip.GetComponent<Renderer>();
        }

        private static void BuildPillars(Transform root, Arena arena, MaterialLibrary mats)
        {
            var pillars = new List<Pillar>(4);
            Vector3[] positions =
            {
                new Vector3(7.4f, 0f, 7.4f),
                new Vector3(-7.4f, 0f, 7.4f),
                new Vector3(-7.4f, 0f, -7.4f),
                new Vector3(7.4f, 0f, -7.4f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                var pillarRoot = new GameObject("Pillar " + (i + 1));
                pillarRoot.transform.SetParent(root, false);
                pillarRoot.transform.position = positions[i];

                PrimitiveFactory.Box(pillarRoot.transform, "Base", new Vector3(0f, 0.2f, 0f),
                    new Vector3(2.4f, 0.4f, 2.4f), mats.Pillar, true);
                PrimitiveFactory.Cylinder(pillarRoot.transform, "Column", new Vector3(0f, 2.15f, 0f), 0.82f, 3.9f,
                    mats.Pillar, true);
                PrimitiveFactory.Box(pillarRoot.transform, "Cap", new Vector3(0f, 4.2f, 0f),
                    new Vector3(2.0f, 0.35f, 2.0f), mats.Pillar, true);

                for (int b = 0; b < 3; b++)
                {
                    var band = PrimitiveFactory.Cylinder(pillarRoot.transform, "Cyan Band",
                        new Vector3(0f, 1.05f + b * 1.05f, 0f), 0.85f, 0.05f, mats.CyanGlow);
                    band.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }

                var lightObject = new GameObject("Pillar Light");
                lightObject.transform.SetParent(pillarRoot.transform, false);
                lightObject.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = GameColors.Cyan;
                light.range = 6f;
                light.intensity = 0.55f;
                light.shadows = LightShadows.None;

                var pillar = pillarRoot.AddComponent<Pillar>();
                pillar.Radius = 1.15f;
                pillars.Add(pillar);
            }

            arena.Pillars = pillars.ToArray();
        }

        private static void BuildReactor(Transform root, Arena arena, MaterialLibrary mats)
        {
            var reactorRoot = new GameObject("Reactor Core");
            reactorRoot.transform.SetParent(root, false);
            reactorRoot.transform.position = new Vector3(0f, 0f, 21.5f);

            PrimitiveFactory.Cylinder(reactorRoot.transform, "Base", new Vector3(0f, 0.5f, 0f), 3.4f, 1f,
                mats.DarkMetal);
            var core = PrimitiveFactory.Cylinder(reactorRoot.transform, "Core", new Vector3(0f, 7f, 0f), 1.5f, 12f,
                mats.ReactorGlow);
            core.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var rings = new List<Renderer>();
            for (int i = 0; i < 5; i++)
            {
                var ring = PrimitiveFactory.Cylinder(reactorRoot.transform, "Ring",
                    new Vector3(0f, 1.8f + i * 2.7f, 0f), 2.7f, 0.22f, mats.CyanGlow);
                ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                rings.Add(ring.GetComponent<Renderer>());
            }

            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Deg2Rad * (45f + i * 90f);
                var strut = PrimitiveFactory.Cylinder(reactorRoot.transform, "Strut",
                    new Vector3(Mathf.Cos(a) * 3.05f, 7f, Mathf.Sin(a) * 3.05f), 0.18f, 14f, mats.Metal);
                strut.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            PrimitiveFactory.Cylinder(reactorRoot.transform, "Cap", new Vector3(0f, 13.2f, 0f), 3.2f, 0.6f,
                mats.DarkMetal);
            PrimitiveFactory.Cylinder(reactorRoot.transform, "Cap Glow", new Vector3(0f, 13.55f, 0f), 1.5f, 0.15f,
                mats.ReactorGlow);

            var lightObject = new GameObject("Reactor Light");
            lightObject.transform.SetParent(reactorRoot.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 7f, -2.5f);
            var reactorLight = lightObject.AddComponent<Light>();
            reactorLight.type = LightType.Point;
            reactorLight.color = new Color(0.1f, 0.8f, 1f);
            reactorLight.range = 34f;
            reactorLight.intensity = 2.4f;
            reactorLight.shadows = LightShadows.None;

            var reactor = reactorRoot.AddComponent<ReactorCore>();
            reactor.Core = core.GetComponent<Renderer>();
            reactor.Rings = rings.ToArray();
            reactor.GlowLight = reactorLight;
            reactor.Initialize();
            arena.Reactor = reactor;
            arena.ReactorLight = reactorLight;

            // Glowing reactor wall on the north side, inside the arena.
            var wallPanel = PrimitiveFactory.Box(root, "Reactor Wall", new Vector3(0f, 3.1f, 14.55f),
                new Vector3(11.5f, 5.4f, 0.18f), mats.DarkMetal);
            wallPanel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            for (int i = 0; i < 4; i++)
            {
                var line = PrimitiveFactory.Box(root, "Wall Line",
                    new Vector3(0f, 2.72f + i * 0.26f, 14.44f),
                    new Vector3(10.4f, 0.035f, 0.03f), mats.CyanLine);
                line.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            var frameLeft = PrimitiveFactory.Box(root, "Frame L", new Vector3(-5.45f, 3.1f, 14.44f),
                new Vector3(0.06f, 5.1f, 0.03f), mats.CyanGlow);
            var frameRight = PrimitiveFactory.Box(root, "Frame R", new Vector3(5.45f, 3.1f, 14.44f),
                new Vector3(0.06f, 5.1f, 0.03f), mats.CyanGlow);
            frameLeft.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            frameRight.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var coreDisc = PrimitiveFactory.Cylinder(root, "Wall Core",
                new Vector3(0f, 3.1f, 14.42f), 1.05f, 0.06f, mats.ReactorGlow,
                false, Quaternion.Euler(90f, 0f, 0f));
            coreDisc.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildProps(Transform root, MaterialLibrary mats)
        {
            Vector3[] cratePositions =
            {
                new Vector3(11.8f, 0.6f, 10.4f),
                new Vector3(-11.8f, 0.6f, 10.4f),
                new Vector3(12.2f, 0.6f, -9.8f),
                new Vector3(-12.2f, 0.6f, -9.8f),
                new Vector3(11.2f, 0.5f, 2.2f),
                new Vector3(-11.2f, 0.5f, -2.2f)
            };

            for (int i = 0; i < cratePositions.Length; i++)
            {
                float size = i < 4 ? 1.2f : 1.0f;
                var crate = PrimitiveFactory.Box(root, "Crate", cratePositions[i],
                    Vector3.one * size, mats.Metal, true);
                PrimitiveFactory.Box(root, "Crate Strip",
                    cratePositions[i] + new Vector3(0f, 0.35f, size * 0.51f),
                    new Vector3(size * 0.62f, 0.05f, 0.02f), mats.CyanLine);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                var pipe = PrimitiveFactory.Cylinder(root, "Pipe",
                    new Vector3(side * 13.6f, 2.1f, 0f), 0.18f, 12f, mats.Metal,
                    false, Quaternion.Euler(90f, 0f, 0f));
                pipe.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                var pipe2 = PrimitiveFactory.Cylinder(root, "Pipe",
                    new Vector3(side * 13.6f, 2.55f, 0f), 0.1f, 12f, mats.Metal,
                    false, Quaternion.Euler(90f, 0f, 0f));
                pipe2.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 consolePos = new Vector3(side * 7.8f, 0.9f, 12.4f);
                PrimitiveFactory.Box(root, "Console", consolePos, new Vector3(2.0f, 1.8f, 0.8f), mats.Metal, true);
                PrimitiveFactory.Box(root, "Screen", consolePos + new Vector3(0f, 0.25f, -0.42f),
                    new Vector3(1.5f, 0.62f, 0.04f), mats.CyanGlow);
            }

            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Deg2Rad * (22.5f + i * 45f);
                var pylon = new GameObject("Pylon");
                pylon.transform.SetParent(root, false);
                pylon.transform.position = new Vector3(Mathf.Cos(a) * 14.9f, 0f, Mathf.Sin(a) * 14.9f);
                PrimitiveFactory.Cylinder(pylon.transform, "Pylon Base", new Vector3(0f, 0.45f, 0f), 0.3f, 0.9f,
                    mats.Metal);
                PrimitiveFactory.Cylinder(pylon.transform, "Pylon Light", new Vector3(0f, 0.95f, 0f), 0.22f, 0.12f,
                    mats.CyanGlow);
            }
        }

        private static void BuildLighting(Transform root, MaterialLibrary mats)
        {
            Light directional = null;
            var lights = Object.FindObjectsByType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    directional = lights[i];
                    break;
                }
            }

            if (directional == null)
            {
                var go = new GameObject("Directional Light");
                go.transform.SetParent(root, false);
                go.transform.rotation = Quaternion.Euler(52f, -38f, 0f);
                directional = go.AddComponent<Light>();
                directional.type = LightType.Directional;
            }

            directional.color = new Color(0.78f, 0.86f, 0.98f);
            directional.intensity = 1.9f;
            directional.shadows = LightShadows.Soft;
            directional.shadowStrength = 0.75f;

            var fill = new GameObject("Arena Fill Light");
            fill.transform.SetParent(root, false);
            fill.transform.position = new Vector3(0f, 11f, -5f);
            var fillLight = fill.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = new Color(0.25f, 0.55f, 0.7f);
            fillLight.range = 32f;
            fillLight.intensity = 1.6f;
            fillLight.shadows = LightShadows.None;

            // Corner accents give the dark metal edges something to catch.
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Deg2Rad * (45f + i * 90f);
                var rim = new GameObject("Rim Light");
                rim.transform.SetParent(root, false);
                rim.transform.position = new Vector3(Mathf.Cos(a) * 9.5f, 5.5f, Mathf.Sin(a) * 9.5f);
                var rimLight = rim.AddComponent<Light>();
                rimLight.type = LightType.Point;
                rimLight.color = new Color(0.3f, 0.8f, 1f);
                rimLight.range = 17f;
                rimLight.intensity = 2.1f;
                rimLight.shadows = LightShadows.None;
            }
        }

        private static void SetupEnvironment()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.24f, 0.30f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.03f, 0.07f, 0.11f);
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 110f;

            var camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                // Brighter blue/teal background so the sky above the walls is never black.
                camera.backgroundColor = new Color(0.04f, 0.10f, 0.16f);
                camera.farClipPlane = 120f;
            }
        }

        private static void SetupPostFx()
        {
            Volume volume = Object.FindAnyObjectByType<Volume>();
            if (volume == null)
            {
                var go = new GameObject("Post FX");
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 10f;
            }

            VolumeProfile profile = volume.profile;
            if (profile == null)
            {
                return;
            }

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.intensity.Override(1.55f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(0.75f, 0.92f, 1f));

            if (!profile.TryGet<Vignette>(out var vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(Color.black);

            if (!profile.TryGet<ColorAdjustments>(out var color))
            {
                color = profile.Add<ColorAdjustments>(true);
            }
            color.contrast.Override(8f);
            color.saturation.Override(8f);
            color.postExposure.Override(0.45f);

            if (!profile.TryGet<Tonemapping>(out var tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>(true);
            }
            tonemapping.mode.Override(TonemappingMode.Neutral);
        }
    }
}
