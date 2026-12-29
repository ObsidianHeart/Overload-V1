using UnityEngine;

namespace Overload
{
    /// <summary>
    /// Small AnimationDriver for a modelled FBX: the gameplay script decides the state from its
    /// own state machine and calls PlayLoop / PlayOneShot; this only calls CrossFade on the
    /// Animator and tracks when a one-shot clip has finished so the caller can return to idle/run.
    /// </summary>
    public class ArtAnimationDriver : MonoBehaviour
    {
        public Animator Animator { get; private set; }
        public string CurrentState { get; private set; }
        public bool OneShotActive => _oneShot && Time.time < _oneShotEndsAt;

        private bool _oneShot;
        private float _oneShotEndsAt;

        public void Bind(Animator animator)
        {
            Animator = animator;
            CurrentState = null;
            _oneShot = false;
            _oneShotEndsAt = 0f;
        }

        /// <summary>Loops a looping state (idle, run, walk, charge...). No-op if already playing it.</summary>
        public void PlayLoop(string state, float fade = 0.1f)
        {
            if (Animator == null)
            {
                return;
            }
            if (CurrentState == state && !_oneShot)
            {
                return;
            }
            CrossFade(state, fade);
            _oneShot = false;
            _oneShotEndsAt = 0f;
        }

        /// <summary>Plays a one-shot state once; duration is the clip length in seconds.</summary>
        public void PlayOneShot(string state, float duration, float fade = 0.1f)
        {
            if (Animator == null)
            {
                return;
            }
            if (CurrentState == state)
            {
                Animator.Play(state, 0, 0f);
            }
            else
            {
                CrossFade(state, fade);
            }
            _oneShot = true;
            _oneShotEndsAt = Time.time + Mathf.Max(0.02f, duration);
        }

        /// <summary>Changes the playback speed (attack-speed buffer), 1 = normal.</summary>
        public void SetSpeed(float speed)
        {
            if (Animator != null)
            {
                Animator.speed = speed;
            }
        }

        /// <summary>Forces the next PlayLoop to crossfade even if the state name matches.</summary>
        public void Invalidate()
        {
            CurrentState = null;
            _oneShot = false;
            _oneShotEndsAt = 0f;
        }

        private void CrossFade(string state, float fade)
        {
            if (fade <= 0f)
            {
                Animator.Play(state, 0, 0f);
            }
            else
            {
                Animator.CrossFadeInFixedTime(state, fade, 0, 0f);
            }
            CurrentState = state;
        }
    }
}
