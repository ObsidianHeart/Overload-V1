using System;
using UnityEngine;

namespace Overload
{
    public class Health : MonoBehaviour
    {
        public float Max { get; private set; } = 100f;
        public float Current { get; private set; } = 100f;
        public bool IsDead { get; private set; }
        public float Normalized => Max <= 0f ? 0f : Mathf.Clamp01(Current / Max);

        public event Action<float, float> Changed;
        public event Action<DamageInfo> Damaged;
        public event Action Died;

        public void Initialize(float max, float current = -1f)
        {
            Max = Mathf.Max(1f, max);
            Current = current < 0f ? Max : Mathf.Clamp(current, 0f, Max);
            IsDead = Current <= 0f;
            Changed?.Invoke(Current, Max);
        }

        public void ApplyDamage(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }

            Current = Mathf.Max(0f, Current - amount);
            Changed?.Invoke(Current, Max);

            if (Current <= 0f)
            {
                IsDead = true;
                Died?.Invoke();
            }
        }

        public void ApplyDamage(DamageInfo info)
        {
            Damaged?.Invoke(info);
            ApplyDamage(info.amount);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }

            Current = Mathf.Min(Max, Current + amount);
            Changed?.Invoke(Current, Max);
        }

        public void SetCurrent(float value)
        {
            Current = Mathf.Clamp(value, 0f, Max);
            IsDead = Current <= 0f;
            Changed?.Invoke(Current, Max);
        }

        public void Kill()
        {
            if (IsDead)
            {
                return;
            }

            Current = 0f;
            IsDead = true;
            Changed?.Invoke(Current, Max);
            Died?.Invoke();
        }
    }
}
