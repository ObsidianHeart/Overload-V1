using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    public class FxManager : MonoBehaviour
    {
        private MaterialLibrary _mats;
        private Transform _root;
        private Mesh _cubeMesh;
        private ObjectPool<FxCube> _cubePool;
        private ObjectPool<FxRing> _ringPool;
        private ObjectPool<FxBeam> _beamPool;
        // Hard caps keep bursts from piling dozens of overlapping effects on top of each other.
        private const int MaxCubes = 40;
        private const int MaxRings = 9;
        private const int MaxBeams = 6;
        private readonly List<FxCube> _cubes = new List<FxCube>(MaxCubes);
        private readonly List<FxRing> _rings = new List<FxRing>(MaxRings);
        private readonly List<FxBeam> _beams = new List<FxBeam>(MaxBeams);

        public void Initialize(MaterialLibrary mats)
        {
            _mats = mats;
            _root = new GameObject("FX Root").transform;

            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temp);

            _cubePool = new ObjectPool<FxCube>(CreateCube, 64, _root, null, cube => cube.ResetVisual());
            _ringPool = new ObjectPool<FxRing>(CreateRing, 20, _root, null, ring => ring.ResetVisual());
            _beamPool = new ObjectPool<FxBeam>(CreateBeam, 12, _root, null, beam => beam.ResetVisual());
        }

        private FxCube CreateCube()
        {
            var go = new GameObject("FX Cube");
            go.transform.SetParent(_root, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = _cubeMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _mats.FxLit;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var cube = go.AddComponent<FxCube>();
            cube.Setup(renderer);
            return cube;
        }

        private FxRing CreateRing()
        {
            var go = new GameObject("FX Ring");
            go.transform.SetParent(_root, false);
            var line = PrimitiveFactory.Line(go, _mats.Additive, 0.12f);
            line.enabled = false;
            var ring = go.AddComponent<FxRing>();
            ring.Setup(line);
            return ring;
        }

        private FxBeam CreateBeam()
        {
            var go = new GameObject("FX Beam");
            go.transform.SetParent(_root, false);
            var line = PrimitiveFactory.Line(go, _mats.Additive, 0.1f);
            line.positionCount = 2;
            line.enabled = false;
            var beam = go.AddComponent<FxBeam>();
            beam.Setup(line);
            return beam;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            for (int i = _cubes.Count - 1; i >= 0; i--)
            {
                if (_cubes[i].Tick(dt))
                {
                    FxCube cube = _cubes[i];
                    _cubes.RemoveAt(i);
                    _cubePool.Release(cube);
                }
            }

            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                if (_rings[i].Tick(dt))
                {
                    FxRing ring = _rings[i];
                    _rings.RemoveAt(i);
                    _ringPool.Release(ring);
                }
            }

            for (int i = _beams.Count - 1; i >= 0; i--)
            {
                if (_beams[i].Tick(dt))
                {
                    FxBeam beam = _beams[i];
                    _beams.RemoveAt(i);
                    _beamPool.Release(beam);
                }
            }
        }

        public void HitSparks(Vector3 position, Color color, int count)
        {
            count = Mathf.Min(count, 6);
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = Random.insideUnitSphere * 5f + Vector3.up * 2.4f;
                SpawnCube(position, velocity, color, Random.Range(0.045f, 0.09f), Random.Range(0.18f, 0.34f), -14f);
            }
        }

        public void DeathBurst(Vector3 position, Color color, int count)
        {
            count = Mathf.Min(count, 9);
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = Random.insideUnitSphere * 6f + Vector3.up * 3.2f;
                Color c = i % 3 == 0 ? GameColors.Orange : color;
                SpawnCube(position, velocity, c, Random.Range(0.07f, 0.17f), Random.Range(0.35f, 0.7f), -15f);
            }
            WorldRing(position, 2.2f, 0.32f, color, 0.12f);
        }

        public void PickupBurst(Vector3 position)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector3 velocity = Random.insideUnitSphere * 3.2f + Vector3.up * 2.4f;
                SpawnCube(position + Vector3.up * 0.4f, velocity, GameColors.Green, Random.Range(0.045f, 0.085f),
                    Random.Range(0.25f, 0.45f), -8f);
            }
            WorldRing(position, 1.8f, 0.3f, GameColors.Green, 0.1f);
        }

        public void DashBurst(Vector3 position, Vector3 direction)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 velocity = direction * Random.Range(1f, 3f) + Random.insideUnitSphere * 2.2f;
                SpawnCube(position + Vector3.up * 0.8f, velocity, GameColors.Cyan, Random.Range(0.035f, 0.075f),
                    Random.Range(0.18f, 0.32f), -6f);
            }
            WorldRing(position, 1.1f, 0.22f, GameColors.Cyan, 0.08f);
        }

        public void Shockwave(Vector3 position, float radius, Color color)
        {
            WorldRing(position, radius, 0.34f, color, 0.22f);
            WorldRing(position, radius * 0.62f, 0.26f, Color.white, 0.13f);
            for (int i = 0; i < 12; i++)
            {
                Vector3 velocity = Random.insideUnitSphere * 7f + Vector3.up * 2f;
                SpawnCube(position + Vector3.up * 0.4f, velocity, color, Random.Range(0.045f, 0.11f),
                    Random.Range(0.28f, 0.55f), -10f);
            }
        }

        public void SpawnFlash(Vector3 position, Color color)
        {
            WorldRing(position, 1.8f, 0.4f, color, 0.14f);
            Beam(position, position + Vector3.up * 4.5f, 0.4f, color, 0.45f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 velocity = Random.insideUnitSphere * 3.5f + Vector3.up * 3.5f;
                SpawnCube(position, velocity, color, Random.Range(0.045f, 0.1f), Random.Range(0.25f, 0.5f), -10f);
            }
        }

        public void WarningRing(Transform follow, float radius, float duration, Color color)
        {
            if (_rings.Count >= MaxRings)
            {
                ReleaseRing(0);
            }
            FxRing ring = _ringPool.Get();
            ring.InitFollow(follow, radius, duration, color, 0.09f, 360f);
            _rings.Add(ring);
        }

        public void WarningLine(Transform follow, Vector3 target, float duration, float width)
        {
            if (_beams.Count >= MaxBeams)
            {
                ReleaseBeam(0);
            }
            FxBeam beam = _beamPool.Get();
            beam.InitFollow(follow, target, duration, GameColors.Orange, width);
            _beams.Add(beam);
        }

        public void SlashArc(Transform follow, float radius, Color color)
        {
            if (_rings.Count >= MaxRings)
            {
                ReleaseRing(0);
            }
            FxRing ring = _ringPool.Get();
            ring.InitArc(follow, radius, 0.16f, color, 0.1f);
            _rings.Add(ring);
        }

        public void Beam(Vector3 start, Vector3 end, float duration, Color color, float width)
        {
            if (_beams.Count >= MaxBeams)
            {
                ReleaseBeam(0);
            }
            FxBeam beam = _beamPool.Get();
            beam.InitWorld(start, end, duration, color, width);
            _beams.Add(beam);
        }

        private void WorldRing(Vector3 center, float radius, float duration, Color color, float width)
        {
            if (_rings.Count >= MaxRings)
            {
                ReleaseRing(0);
            }
            FxRing ring = _ringPool.Get();
            ring.InitWorld(center, radius, duration, color, width, 360f);
            _rings.Add(ring);
        }

        private void ReleaseRing(int index)
        {
            FxRing ring = _rings[index];
            _rings.RemoveAt(index);
            _ringPool.Release(ring);
        }

        private void ReleaseBeam(int index)
        {
            FxBeam beam = _beams[index];
            _beams.RemoveAt(index);
            _beamPool.Release(beam);
        }

        private void SpawnCube(Vector3 position, Vector3 velocity, Color color, float size, float life, float gravity)
        {
            if (_cubes.Count >= MaxCubes)
            {
                FxCube oldest = _cubes[0];
                _cubes.RemoveAt(0);
                _cubePool.Release(oldest);
            }
            FxCube cube = _cubePool.Get();
            cube.Init(position, velocity, color, size, life, gravity);
            _cubes.Add(cube);
        }
    }

    public class FxCube : MonoBehaviour
    {
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Vector3 _velocity;
        private Color _color;
        private float _size;
        private float _life;
        private float _maxLife;
        private float _gravity;

        public void Setup(MeshRenderer renderer)
        {
            _renderer = renderer;
            _mpb = new MaterialPropertyBlock();
        }

        public void Init(Vector3 position, Vector3 velocity, Color color, float size, float life, float gravity)
        {
            transform.position = position;
            transform.localScale = Vector3.one * size;
            _velocity = velocity;
            _color = color;
            _size = size;
            _life = life;
            _maxLife = life;
            _gravity = gravity;

            _mpb.SetColor("_BaseColor", GameColors.Hdr(color, 0.4f));
            _mpb.SetColor("_EmissionColor", GameColors.Hdr(color, 2.3f));
            _renderer.SetPropertyBlock(_mpb);
        }

        public bool Tick(float dt)
        {
            _life -= dt;
            if (_life <= 0f)
            {
                return true;
            }

            _velocity += Vector3.up * (_gravity * dt);
            transform.position += _velocity * dt;
            transform.Rotate(180f * dt, 140f * dt, 90f * dt, Space.Self);
            float t = _life / _maxLife;
            transform.localScale = Vector3.one * (_size * (0.25f + t * 0.75f));
            return false;
        }

        public void ResetVisual()
        {
            if (_renderer != null)
            {
                _renderer.SetPropertyBlock(null);
            }
        }
    }

    public class FxRing : MonoBehaviour
    {
        private LineRenderer _line;
        private Transform _follow;
        private Vector3 _center;
        private Vector3 _forward = Vector3.forward;
        private float _radius;
        private float _duration;
        private float _life;
        private float _width;
        private float _arc;
        private bool _local;
        private Color _color;

        public void Setup(LineRenderer line)
        {
            _line = line;
        }

        public void InitWorld(Vector3 center, float radius, float duration, Color color, float width, float arc)
        {
            _follow = null;
            _local = false;
            _line.useWorldSpace = true;
            _line.transform.SetParent(null, false);
            _line.transform.position = Vector3.zero;
            _center = center;
            _forward = Vector3.forward;
            _radius = radius;
            _duration = duration;
            _life = duration;
            _width = width;
            _arc = arc;
            _color = color;
            _line.enabled = true;
            UpdateVisual(0f);
        }

        public void InitFollow(Transform follow, float radius, float duration, Color color, float width, float arc)
        {
            _follow = follow;
            _local = true;
            _line.useWorldSpace = false;
            _line.transform.SetParent(follow, false);
            // Local-space vertices are relative to the ring object, so it must sit exactly on its follow target.
            _line.transform.localPosition = Vector3.zero;
            _line.transform.localRotation = Quaternion.identity;
            _center = Vector3.zero;
            _forward = Vector3.forward;
            _radius = radius;
            _duration = duration;
            _life = duration;
            _width = width;
            _arc = arc;
            _color = color;
            _line.enabled = true;
            UpdateVisual(0f);
        }

        public void InitArc(Transform follow, float radius, float duration, Color color, float width)
        {
            InitFollow(follow, radius, duration, color, width, 120f);
            // Local-space line parented to the player: local forward already follows the player's facing.
            _forward = Vector3.forward;
        }

        public bool Tick(float dt)
        {
            if (_follow == null && _local)
            {
                return true;
            }

            _life -= dt;
            if (_life <= 0f)
            {
                return true;
            }

            float t = 1f - _life / _duration;
            UpdateVisual(t);
            return false;
        }

        private void UpdateVisual(float t)
        {
            float eased = 1f - Mathf.Pow(1f - t, 2f);
            float radius = Mathf.Lerp(0.25f, _radius, eased);
            int segments = Mathf.Clamp(Mathf.RoundToInt(_arc / 5f), 12, 96);
            bool full = _arc >= 359f;
            int points = full ? segments : segments + 1;
            _line.positionCount = points;

            Vector3 center = _center;
            if (_local)
            {
                _forward = Vector3.forward;
            }

            float startAngle = full ? 0f : -_arc * 0.5f;
            for (int i = 0; i < points; i++)
            {
                float a = full ? (360f * i / segments) : Mathf.Lerp(startAngle, startAngle + _arc, i / (float)segments);
                Vector3 dir;
                if (full)
                {
                    dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0f, Mathf.Sin(a * Mathf.Deg2Rad));
                }
                else
                {
                    dir = Quaternion.AngleAxis(a, Vector3.up) * _forward;
                }
                _line.SetPosition(i, center + dir * radius + Vector3.up * 0.06f);
            }

            Color c = Color.Lerp(_color, Color.clear, t);
            c.a *= 0.72f;
            _line.startColor = c;
            _line.endColor = c;
            _line.startWidth = _width * (1f - t * 0.65f);
            _line.endWidth = _line.startWidth;
        }

        public void ResetVisual()
        {
            if (_line != null)
            {
                _line.enabled = false;
                _line.positionCount = 0;
                _line.transform.SetParent(null, false);
            }
            _follow = null;
        }
    }

    public class FxBeam : MonoBehaviour
    {
        private LineRenderer _line;
        private Transform _follow;
        private Vector3 _start;
        private Vector3 _end;
        private float _duration;
        private float _life;
        private float _width;
        private Color _color;

        public void Setup(LineRenderer line)
        {
            _line = line;
        }

        public void InitWorld(Vector3 start, Vector3 end, float duration, Color color, float width)
        {
            _follow = null;
            _line.useWorldSpace = true;
            _line.transform.SetParent(null, false);
            _start = start;
            _end = end;
            _duration = duration;
            _life = duration;
            _width = width;
            _color = color;
            _line.enabled = true;
            UpdateVisual(0f);
        }

        public void InitFollow(Transform follow, Vector3 target, float duration, Color color, float width)
        {
            _follow = follow;
            _line.useWorldSpace = true;
            _line.transform.SetParent(null, false);
            _end = target;
            _duration = duration;
            _life = duration;
            _width = width;
            _color = color;
            _line.enabled = true;
            UpdateVisual(0f);
        }

        public bool Tick(float dt)
        {
            _life -= dt;
            if (_life <= 0f)
            {
                return true;
            }

            float t = 1f - _life / _duration;
            UpdateVisual(t);
            return false;
        }

        private void UpdateVisual(float t)
        {
            if (_follow != null)
            {
                _start = _follow.position + Vector3.up * 1.6f;
            }
            _line.positionCount = 2;
            _line.SetPosition(0, _start);
            _line.SetPosition(1, _end);
            Color c = Color.Lerp(_color, Color.clear, t);
            c.a *= 0.9f;
            _line.startColor = c;
            _line.endColor = c;
            _line.startWidth = _width * (1f - t * 0.5f);
            _line.endWidth = _line.startWidth;
        }

        public void ResetVisual()
        {
            if (_line != null)
            {
                _line.enabled = false;
                _line.positionCount = 0;
                _line.transform.SetParent(null, false);
            }
            _follow = null;
        }
    }
}
