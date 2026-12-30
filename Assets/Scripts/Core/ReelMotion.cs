using System;

namespace SlotGame
{
    /// <summary>Reel movement curve: accelerate, cruise, brake, then a small mechanical bounce.</summary>
    public static class ReelMotion
    {
        private const float Accelerate = 0.08f;  // share of travel time
        private const float Brake = 0.4f;        // share of travel time
        private const float TravelEnd = 0.9f;    // share of total time; the rest is the bounce
        private const float Overshoot = 0.18f;   // in symbols

        /// <summary>Symbols travelled at normalised time 0..1 for a spin covering <paramref name="distance"/> symbols.</summary>
        public static float Travelled(float time, float distance)
        {
            if (time >= 1f) return distance;

            if (time >= TravelEnd)
            {
                float u = (time - TravelEnd) / (1f - TravelEnd);
                return distance + Overshoot * (float)Math.Sin(u * Math.PI);
            }

            float t = Math.Max(time, 0f) / TravelEnd;
            float peak = 1f / (1f - Accelerate / 2f - Brake / 2f);

            if (t < Accelerate) return distance * peak * t * t / (2f * Accelerate);
            if (t < 1f - Brake) return distance * peak * (t - Accelerate / 2f);
            float left = 1f - t;
            return distance * (1f - peak * left * left / (2f * Brake));
        }
    }
}
