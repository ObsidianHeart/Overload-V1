using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    /// <summary>
    /// First-person stun grenade landing preview: a yellow arc matching StunGrenade's flight path
    /// plus a landing ring on the ground at the computed target point.
    /// </summary>
    public class GrenadePreview : MonoBehaviour
    {
        private const int ArcSegments = 28;
        private const int RingSegments = 40;
        private const float ArcWidth = 0.055f;
        private const float RingWidth = 0.09f;
        private const float RingRadius = 0.6f;
        private const float GroundY = 0.06f;

        private LineRenderer _arc;
        private LineRenderer _ring;
        private bool _visible;

        public bool Visible => _visible;
        public LineRenderer Arc => _arc;
        public LineRenderer Ring => _ring;

        public void Initialize(Material additive)
        {
            var arcObject = new GameObject("Grenade Preview Arc");
            arcObject.transform.SetParent(transform, false);
            _arc = PrimitiveFactory.Line(arcObject, additive, ArcWidth);
            _arc.useWorldSpace = true;
            _arc.positionCount = ArcSegments + 1;
            _arc.startColor = GameColors.Alpha(GameColors.StunYellow, 0.95f);
            _arc.endColor = GameColors.Alpha(GameColors.StunYellow, 0.55f);
            _arc.enabled = false;

            var ringObject = new GameObject("Grenade Preview Landing");
            ringObject.transform.SetParent(transform, false);
            _ring = PrimitiveFactory.Line(ringObject, additive, RingWidth, true);
            _ring.useWorldSpace = true;
            Color ringColor = GameColors.Alpha(GameColors.StunYellow, 0.95f);
            _ring.startColor = ringColor;
            _ring.endColor = ringColor;
            _ring.enabled = false;

            _visible = false;
        }

        public void Show(Vector3 start, Vector3 target)
        {
            if (_arc == null || _ring == null)
            {
                return;
            }
            _visible = true;

            // Same arc as StunGrenade.Update: flat lerp start->target plus a sin(t*pi)*2.1 lift,
            // ending 0.35 m above the ground point where the pulse triggers.
            for (int i = 0; i <= ArcSegments; i++)
            {
                float t = i / (float)ArcSegments;
                Vector3 flat = Vector3.Lerp(start, target, t);
                float height = Mathf.Sin(t * Mathf.PI) * 2.1f;
                _arc.SetPosition(i, new Vector3(flat.x, Mathf.Lerp(start.y, 0.35f, t) + height, flat.z));
            }

            Vector3 landing = new Vector3(target.x, GroundY, target.z);
            PrimitiveFactory.SetCircle(_ring, landing, RingRadius, RingSegments);

            if (!_arc.enabled)
            {
                _arc.enabled = true;
            }
            if (!_ring.enabled)
            {
                _ring.enabled = true;
            }
        }

        public void Hide()
        {
            _visible = false;
            if (_arc != null && _arc.enabled)
            {
                _arc.enabled = false;
            }
            if (_ring != null && _ring.enabled)
            {
                _ring.enabled = false;
            }
        }
    }
}
