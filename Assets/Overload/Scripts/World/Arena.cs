using System.Collections.Generic;
using UnityEngine;

namespace Overload
{
    public class Arena : MonoBehaviour
    {
        public SpawnGate[] Gates;
        public Pillar[] Pillars;
        public ReactorCore Reactor;
        public Light ReactorLight;
        public Vector3 Center = Vector3.zero;
        public float Apothem = GameConfig.ArenaApothem;
        public float Radius = GameConfig.ArenaRadius;

        private readonly List<Vector3> _edgeNormals = new List<Vector3>(8);

        public void Initialize()
        {
            _edgeNormals.Clear();
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Deg2Rad * (i * 45f);
                _edgeNormals.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
        }

        public Vector3 ClampToBounds(Vector3 position, float radius)
        {
            float limit = Apothem - radius;
            for (int i = 0; i < _edgeNormals.Count; i++)
            {
                Vector3 n = _edgeNormals[i];
                float d = Vector3.Dot(position, n);
                if (d > limit)
                {
                    position -= n * (d - limit);
                }
            }
            return position;
        }

        public SpawnGate GateFarthestFrom(Vector3 position)
        {
            SpawnGate best = null;
            float bestDistance = -1f;
            for (int i = 0; i < Gates.Length; i++)
            {
                float d = (Gates[i].SpawnPoint.position - position).sqrMagnitude;
                if (d > bestDistance)
                {
                    bestDistance = d;
                    best = Gates[i];
                }
            }
            return best;
        }

        public SpawnGate GateByIndex(int index)
        {
            if (Gates == null || Gates.Length == 0)
            {
                return null;
            }
            return Gates[((index % Gates.Length) + Gates.Length) % Gates.Length];
        }

        public void SetWave(int wave)
        {
            if (Reactor != null)
            {
                Reactor.SetWave(wave);
            }
        }

        public void SetAlarm(bool alarm)
        {
            if (Reactor != null)
            {
                Reactor.SetAlarm(alarm);
            }
        }
    }
}
