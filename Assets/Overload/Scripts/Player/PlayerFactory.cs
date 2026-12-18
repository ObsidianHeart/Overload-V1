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

            Transform torso = new GameObject("Torso").transform;
            torso.SetParent(visual, false);
            torso.localPosition = new Vector3(0f, 0.95f, 0f);

            var body = PrimitiveFactory.Capsule(torso, "Body", Vector3.zero, 0.32f, 0.9f, mats.Metal);
            body.transform.localRotation = Quaternion.identity;

            PrimitiveFactory.Box(torso, "Chest Plate", new Vector3(0f, 0.05f, 0.1f),
                new Vector3(0.64f, 0.42f, 0.28f), mats.DarkMetal);
            PrimitiveFactory.Box(torso, "Chest Light", new Vector3(0f, 0.1f, 0.255f),
                new Vector3(0.2f, 0.06f, 0.02f), mats.CyanGlow);

            PrimitiveFactory.Box(torso, "Backpack", new Vector3(0f, 0.08f, -0.31f),
                new Vector3(0.44f, 0.48f, 0.22f), mats.DarkMetal);
            PrimitiveFactory.Cylinder(torso, "Backpack Core", new Vector3(0f, 0.08f, -0.44f), 0.12f, 0.05f,
                mats.CyanGlow, false, Quaternion.Euler(90f, 0f, 0f));

            Transform head = new GameObject("Head").transform;
            head.SetParent(torso, false);
            head.localPosition = new Vector3(0f, 0.56f, 0f);
            PrimitiveFactory.Sphere(head, "Head Shell", Vector3.zero, 0.4f, mats.Metal);
            PrimitiveFactory.Box(head, "Visor", new Vector3(0f, 0.01f, 0.185f),
                new Vector3(0.31f, 0.1f, 0.06f), mats.CyanGlow);
            PrimitiveFactory.Cylinder(head, "Antenna", new Vector3(0.12f, 0.27f, -0.04f), 0.015f, 0.2f, mats.DarkMetal);
            PrimitiveFactory.Sphere(head, "Antenna Tip", new Vector3(0.12f, 0.38f, -0.04f), 0.055f, mats.CyanGlow);

            PrimitiveFactory.Box(torso, "Shoulder L", new Vector3(-0.44f, 0.19f, 0f),
                new Vector3(0.24f, 0.17f, 0.28f), mats.Metal);
            PrimitiveFactory.Box(torso, "Shoulder R", new Vector3(0.44f, 0.19f, 0f),
                new Vector3(0.24f, 0.17f, 0.28f), mats.Metal);

            Transform armL = new GameObject("Arm L").transform;
            armL.SetParent(torso, false);
            armL.localPosition = new Vector3(-0.45f, 0.12f, 0f);
            PrimitiveFactory.Capsule(armL, "Arm L Mesh", new Vector3(0f, -0.22f, 0f), 0.1f, 0.46f, mats.DarkMetal);
            PrimitiveFactory.Sphere(armL, "Hand L", new Vector3(0f, -0.47f, 0f), 0.17f, mats.Metal);

            Transform armR = new GameObject("Arm R").transform;
            armR.SetParent(torso, false);
            armR.localPosition = new Vector3(0.45f, 0.12f, 0f);
            PrimitiveFactory.Capsule(armR, "Arm R Mesh", new Vector3(0f, -0.22f, 0f), 0.1f, 0.46f, mats.DarkMetal);
            PrimitiveFactory.Sphere(armR, "Hand R", new Vector3(0f, -0.47f, 0f), 0.17f, mats.Metal);

            Transform wrench = new GameObject("Wrench").transform;
            wrench.SetParent(armR, false);
            wrench.localPosition = new Vector3(0f, -0.52f, 0.06f);
            PrimitiveFactory.Cylinder(wrench, "Wrench Handle", new Vector3(0f, 0f, 0.18f), 0.032f, 0.42f,
                mats.Metal, false, Quaternion.Euler(90f, 0f, 0f));
            PrimitiveFactory.Box(wrench, "Wrench Head", new Vector3(0f, 0f, 0.43f),
                new Vector3(0.2f, 0.14f, 0.2f), mats.DarkMetal);
            PrimitiveFactory.Box(wrench, "Wrench Tip", new Vector3(0f, 0f, 0.54f),
                new Vector3(0.18f, 0.05f, 0.06f), mats.CyanGlow);

            Transform legL = new GameObject("Leg L").transform;
            legL.SetParent(visual, false);
            legL.localPosition = new Vector3(-0.18f, 0.82f, 0f);
            PrimitiveFactory.Capsule(legL, "Leg L Mesh", new Vector3(0f, -0.33f, 0f), 0.13f, 0.66f, mats.DarkMetal);
            PrimitiveFactory.Box(legL, "Foot L", new Vector3(0f, -0.72f, 0.08f),
                new Vector3(0.24f, 0.15f, 0.38f), mats.Metal);

            Transform legR = new GameObject("Leg R").transform;
            legR.SetParent(visual, false);
            legR.localPosition = new Vector3(0.18f, 0.82f, 0f);
            PrimitiveFactory.Capsule(legR, "Leg R Mesh", new Vector3(0f, -0.33f, 0f), 0.13f, 0.66f, mats.DarkMetal);
            PrimitiveFactory.Box(legR, "Foot R", new Vector3(0f, -0.72f, 0.08f),
                new Vector3(0.24f, 0.15f, 0.38f), mats.Metal);

            var lightObject = new GameObject("Player Light");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = GameColors.Cyan;
            light.range = 4.5f;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;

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

            visuals.Setup(controller, torso, head, armL, armR, legL, legR, wrench, trail);
            controller.SetupVisuals(visuals, trail, aimLine);

            return controller;
        }
    }
}
