using System;
using UnityEngine;

namespace Overload
{
    public class ChargeMeter : MonoBehaviour
    {
        public float Current { get; private set; }
        public float Max => GameConfig.ChargeMax;
        public bool IsFull => Current >= GameConfig.ChargeMax - 0.01f;
        public float Normalized => Mathf.Clamp01(Current / GameConfig.ChargeMax);

        public event Action<float, float> Changed;
        public event Action Full;

        private float _idleTime;
        private int _lastShownValue = -1;

        public void Reset()
        {
            Current = 0f;
            _idleTime = 0f;
            _lastShownValue = -1;
            Notify();
        }

        public void Add(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            bool wasFull = IsFull;
            Current = Mathf.Min(GameConfig.ChargeMax, Current + amount);
            Notify();
            if (!wasFull && IsFull)
            {
                Full?.Invoke();
            }
        }

        public void SpendAll()
        {
            Current = 0f;
            _idleTime = 0f;
            Notify();
        }

        public void Tick(float dt, bool moving, bool dashing, bool attacking)
        {
            if (moving || dashing || attacking)
            {
                _idleTime = 0f;
                return;
            }

            _idleTime += dt;
            if (_idleTime > GameConfig.ChargeDrainDelay && Current > 0f)
            {
                Current = Mathf.Max(0f, Current - GameConfig.ChargeDrainPerSecond * dt);
                Notify();
            }
        }

        private void Notify()
        {
            int rounded = Mathf.RoundToInt(Current);
            if (rounded == _lastShownValue)
            {
                return;
            }
            _lastShownValue = rounded;
            Changed?.Invoke(Current, GameConfig.ChargeMax);
        }
    }
}
