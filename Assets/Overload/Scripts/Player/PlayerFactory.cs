using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    public static class PlayerFactory
    {
        public static PlayerController Create(MaterialLibrary mats)
        {
            var root = new GameObject("Player");
            root.tag = "Player";
            root.transform.position = new Vector3(0f, 0f, 0f);

            var cc = root.AddComponent<CharacterController>();
            cc.height = GameConfig.PlayerHeight;
            cc.radius = GameConfig.PlayerRadius;
            cc.center = new Vector3(0f, GameConfig.PlayerHeight * 0.5f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            root.AddComponent<Health>();
            root.AddComponent<PlayerHealth>();
            root.AddComponent<ChargeMeter>();
            root.AddComponent<PlayerCombat>();
            root.AddComponent<PlayerEffects>();
            var controller = root.AddComponent<PlayerController>();
            var visuals = root.AddComponent<PlayerVisuals>();

            Transform visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Modelled player (Assets/Art/Models/Player.fbx, with Wrench_TP on hand.R) via the
            // Resources library. Falls back to a simple stand-in if the art asset is missing.
            Animator modelAnimator;
            GameObject model = ArtModelLibrary.Spawn("Player", visual, out modelAnimator);
            if (model == null)
            {
                Debug.LogWarning("[Overload] ArtModelLibrary has no 'Player' model; using placeholder visuals.");
                BuildPlaceholder(visual, mats);
            }
            ArtAnimationDriver driver = ArtModelLibrary.DriverOf(model);

            var lightObject = new GameObject("Player Light");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = GameColors.Cyan;
            light.range = 4.5f;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;

            // Cyan rim/under light until real model arrives; will be dimmed in FP view.
            var rimLightObject = new GameObject("Player Rim Light");
            rimLightObject.transform.SetParent(root.transform, false);
            rimLightObject.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            var rimLight = rimLightObject.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.color = GameColors.Cyan;
            rimLight.range = 2.8f;
            rimLight.intensity = 0.85f;
            rimLight.shadows = LightShadows.None;

            var trailObject = new GameObject("Dash Trail");
            trailObject.transform.SetParent(root.transform, false);
            trailObject.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            var trail = trailObject.AddComponent<TrailRenderer>();
            trail.material = mats.Additive;
            trail.time = 0.3f;
            trail.minVertexDistance = 0.05f;
            trail.widthMultiplier = 1f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 0f));
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.autodestruct = false;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(GameColors.Cyan, 0f),
                    new GradientColorKey(new Color(0.4f, 0.95f, 1f), 0.35f),
                    new GradientColorKey(GameColors.Cyan, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.8f, 0f),
                    new GradientAlphaKey(0.45f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = gradient;
            trail.emitting = false;

            var aimObject = new GameObject("Aim Marker");
            aimObject.transform.SetParent(root.transform, false);
            var aimLine = PrimitiveFactory.Line(aimObject, mats.Additive, 0.055f, true);
            PrimitiveFactory.SetCircle(aimLine, Vector3.zero, 0.55f, 28);
            aimLine.startColor = GameColors.Alpha(GameColors.Cyan, 0.8f);
            aimLine.endColor = GameColors.Alpha(GameColors.Cyan, 0.8f);
            aimObject.SetActive(false);

            visuals.Setup(controller, visual, driver, trail);
            controller.SetupVisuals(visuals, trail, aimLine);

            return controller;
        }

        private static void BuildPlaceholder(Transform visual, MaterialLibrary mats)
        {
            var torso = new GameObject("Torso").transform;
            torso.SetParent(visual, false);
            torso.localPosition = new Vector3(0f, 0.95f, 0f);
            var body = PrimitiveFactory.Capsule(torso, "Body", Vector3.zero, 0.32f, 0.9f, mats.Metal);
            body.transform.localRotation = Quaternion.identity;
            PrimitiveFactory.Box(torso, "Chest Light", new Vector3(0f, 0.1f, 0.255f),
                new Vector3(0.2f, 0.06f, 0.02f), mats.CyanGlow);
            PrimitiveFactory.Sphere(torso, "Head", new Vector3(0f, 0.56f, 0f), 0.4f, mats.Metal);
            PrimitiveFactory.Box(torso, "Visor", new Vector3(0f, 0.57f, 0.185f),
                new Vector3(0.31f, 0.1f, 0.06f), mats.CyanGlow);
            PrimitiveFactory.Capsule(visual, "Leg L Mesh", new Vector3(-0.18f, 0.49f, 0f), 0.13f, 0.66f,
                mats.DarkMetal);
            PrimitiveFactory.Capsule(visual, "Leg R Mesh", new Vector3(0.18f, 0.49f, 0f), 0.13f, 0.66f,
                mats.DarkMetal);
        }
    }
}
