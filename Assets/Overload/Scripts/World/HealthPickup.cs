using UnityEngine;

namespace Overload
{
    public class HealthPickup : MonoBehaviour
    {
        private PlayerController _player;
        private FxManager _fx;
        private AudioManager _audio;
        private GameUI _ui;
        private Vector3 _basePosition;
        private float _lifetime = 45f;
        private float _bobOffset;

        public static HealthPickup Create(Vector3 position, MaterialLibrary mats, FxManager fx, AudioManager audio,
            PlayerController player, GameUI ui = null)
        {
            var root = new GameObject("Health Cell");
            root.transform.position = position;
            var pickup = root.AddComponent<HealthPickup>();
            pickup._player = player;
            pickup._fx = fx;
            pickup._audio = audio;
            pickup._ui = ui;
            pickup._basePosition = position;
            pickup._bobOffset = Random.value * 6f;

            var body = PrimitiveFactory.Cylinder(root.transform, "Cell Body", new Vector3(0f, 0.32f, 0f), 0.2f, 0.42f,
                mats.GreenGlow);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            PrimitiveFactory.Cylinder(root.transform, "Cap Top", new Vector3(0f, 0.56f, 0f), 0.1f, 0.08f, mats.Metal);
            PrimitiveFactory.Cylinder(root.transform, "Cap Bottom", new Vector3(0f, 0.08f, 0f), 0.1f, 0.08f, mats.Metal);

            for (int i = 0; i < 2; i++)
            {
                PrimitiveFactory.Box(root.transform, "Cell Strip",
                    new Vector3(0f, 0.22f + i * 0.2f, 0.205f), new Vector3(0.26f, 0.045f, 0.02f), mats.WhiteGlow);
            }

            var lightObject = new GameObject("Cell Light");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = GameColors.Green;
            light.range = 3.2f;
            light.intensity = 0.7f;
            light.shadows = LightShadows.None;

            return pickup;
        }

        private void Update()
        {
            _lifetime -= Time.deltaTime;
            if (_lifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            float bob = Mathf.Sin(Time.time * 2.4f + _bobOffset) * 0.1f;
            transform.position = _basePosition + Vector3.up * (0.08f + bob);
            transform.Rotate(0f, 95f * Time.deltaTime, 0f, Space.World);

            if (_player == null || !_player.IsAlive)
            {
                return;
            }

            Vector3 delta = _player.transform.position - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude <= 1.3f * 1.3f)
            {
                _player.Heal(GameConfig.WaveHealAmount);
                if (_fx != null)
                {
                    _fx.PickupBurst(transform.position);
                }
                if (_audio != null)
                {
                    _audio.Play(SfxId.Pickup, 1f, 0.9f);
                }
                if (_ui != null)
                {
                    _ui.NotifyHealthCellCollected();
                }
                Destroy(gameObject);
            }
        }
    }
}
