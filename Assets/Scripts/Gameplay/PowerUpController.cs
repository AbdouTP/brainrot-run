using System;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Timers of the active power-ups (durations come from the shop upgrades).</summary>
    public class PowerUpController
    {
        private readonly float[] _remaining = new float[4];
        private readonly float[] _duration = new float[4];

        public event Action<PowerUpType> Activated;
        public event Action<PowerUpType> Expired;

        public bool IsActive(PowerUpType t) => _remaining[(int)t] > 0f;
        public float Remaining(PowerUpType t) => _remaining[(int)t];
        public float Remaining01(PowerUpType t) => _duration[(int)t] > 0f ? Mathf.Clamp01(_remaining[(int)t] / _duration[(int)t]) : 0f;

        public void Activate(PowerUpType t)
        {
            float d = Economy.GetPowerUpDuration(t);
            _duration[(int)t] = d;
            _remaining[(int)t] = d;
            Activated?.Invoke(t);
        }

        /// <summary>Ends a power-up early (shield absorbed a hit).</summary>
        public void Consume(PowerUpType t)
        {
            if (_remaining[(int)t] <= 0f) return;
            _remaining[(int)t] = 0f;
            Expired?.Invoke(t);
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_remaining[i] <= 0f) continue;
                _remaining[i] -= dt;
                if (_remaining[i] <= 0f)
                {
                    _remaining[i] = 0f;
                    Expired?.Invoke((PowerUpType)i);
                }
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_remaining[i] > 0f)
                {
                    _remaining[i] = 0f;
                    Expired?.Invoke((PowerUpType)i);
                }
            }
        }
    }
}
