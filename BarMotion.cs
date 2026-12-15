using System;

namespace StardewStyleFishing;

public enum BarPhysics
{
    Inertia,
    Classic
}

internal struct BarMotion
{
    private float velocity;

    internal float Advance(float center, float halfHeight, float seconds, bool held, FishingSettings settings)
    {
        float top = 1f - halfHeight;
        if (settings.Physics == BarPhysics.Classic)
            return Math.Clamp(center + (held ? settings.Rise : -settings.Fall) * seconds, halfHeight, top);

        // Short steps keep impacts consistent across frame rates and during frame drops.
        int steps = Math.Max(1, (int)Math.Ceiling(seconds * 240f));
        float dt = seconds / steps;
        float acceleration = held ? settings.RiseAcceleration : -settings.Gravity;
        for (int i = 0; i < steps; i++)
        {
            float previous = velocity;
            velocity = Math.Clamp(previous + acceleration * dt, -settings.MaxFallSpeed, settings.MaxRiseSpeed);
            center += (previous + velocity) * 0.5f * dt;
            if (center >= top && velocity > 0f)
            {
                center = top;
                velocity = 0f;
            }
            else if (center <= halfHeight && velocity < 0f)
            {
                center = halfHeight;
                // Settle small impacts instead of bouncing forever at the bottom.
                float rebound = -velocity * settings.BounceStrength;
                velocity = rebound > 0.08f ? Math.Min(rebound, settings.MaxRiseSpeed) : 0f;
            }
        }
        return Math.Clamp(center, halfHeight, top);
    }
}
