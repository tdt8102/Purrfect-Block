using System;

namespace PB.Utils
{
    /// <summary>
    /// Damped spring toward a target. Fixed-substep semi-implicit Euler so it stays stable at any frame rate.
    /// Presentation only: never feeds back into gameplay.
    /// </summary>
    public struct SpringFloat
    {
        public float Value;
        public float Velocity;
        public float Target;
        public float Frequency; // Hz
        public float Damping;   // damping ratio (1 = critical)

        const float MaxSubStep = 1f / 120f;
        const float MaxDelta = 0.1f;      // clamp frame hitches
        const int MaxSteps = 96;
        const float StabilityLimit = 0.5f; // keep omega * h * max(1, damping) below this (semi-implicit Euler needs < 1 with damping)

        public SpringFloat(float value, float frequency, float damping)
        {
            Value = value; Velocity = 0f; Target = value; Frequency = frequency; Damping = damping;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (dt > MaxDelta) dt = MaxDelta;
            float w = 2f * (float)Math.PI * Frequency;
            float stiff = w * Math.Max(1f, Damping);
            int steps = (int)Math.Ceiling(Math.Max(dt / MaxSubStep, dt * stiff / StabilityLimit));
            if (steps > MaxSteps) steps = MaxSteps;
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                float accel = w * w * (Target - Value) - 2f * Damping * w * Velocity;
                Velocity += accel * h;
                Value += Velocity * h;
            }
        }

        /// <summary>Snap to the target once both displacement and speed are negligible (exact rest pose).</summary>
        public bool SettleIfClose(float eps)
        {
            if (Math.Abs(Value - Target) < eps && Math.Abs(Velocity) < eps)
            {
                Value = Target; Velocity = 0f; return true;
            }
            return false;
        }

        public void Kick(float velocity) { Velocity += velocity; }
        public void SnapTo(float v) { Value = v; Target = v; Velocity = 0f; }
    }
}
