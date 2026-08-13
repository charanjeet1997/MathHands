using System;
using UnityEngine;

namespace MathHands
{
    /// <summary>
    /// Counts down one problem. Stopped, not just ignored, during answer feedback so the
    /// celebration delay never eats into the next problem's clock.
    /// </summary>
    public class RoundTimer
    {
        public float Duration { get; }
        public float SecondsRemaining { get; private set; }
        public bool IsRunning { get; private set; }

        public float Normalized => Duration <= 0f ? 0f : Mathf.Clamp01(SecondsRemaining / Duration);

        public event Action Expired;

        public RoundTimer(float duration = 10f)
        {
            Duration = Mathf.Max(0.1f, duration);
            SecondsRemaining = Duration;
        }

        public void Begin()
        {
            SecondsRemaining = Duration;
            IsRunning = true;
        }

        public void Stop()
        {
            IsRunning = false;
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning)
            {
                return;
            }

            SecondsRemaining -= deltaTime;
            if (SecondsRemaining > 0f)
            {
                return;
            }

            SecondsRemaining = 0f;
            IsRunning = false;
            Expired?.Invoke();
        }
    }
}
