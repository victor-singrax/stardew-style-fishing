using System;

namespace StardewStyleFishing;

public enum FishMovement
{
    Dynamic,
    Fixed
}

// One instance per cast. Random choices depend on movement time, never frame count.
internal sealed class FishMotion
{
    private readonly Random random;
    private readonly SpeciesProfile profile;
    private readonly float difficulty;
    private readonly float speed;
    private float restAfter;
    private float start = 0.5f, target = 0.5f;
    private float departure, arrival, nextMove, leaveBottomUntil, leaveTopUntil;

    internal FishMotion(SpeciesProfile profile, int seed, float speed)
    {
        this.profile = profile;
        random = new Random(seed);
        difficulty = profile.Rating / 100f;
        this.speed = speed;
        restAfter = ActiveDuration();
    }

    private float ActiveDuration()
    {
        return Range(1.6f, 2.4f) + difficulty * 1.4f;
    }

    private float Range(float low, float high) => low + (high - low) * (float)random.NextDouble();

    internal float Position(float time)
    {
        while (time >= nextMove)
            PickDestination();

        if (time >= arrival) return target;
        float t = (time - departure) / (arrival - departure);
        return start + (target - start) * t * t * (3f - 2f * t);
    }

    private void PickDestination()
    {
        start = target;
        departure = nextMove;
        var leg = profile.SampleLeg(random);
        float spread = 0.08f + difficulty * 0.14f;
        bool resting = departure >= restAfter;
        bool dart = !resting && random.NextDouble() < difficulty * difficulty * 0.32f;
        target = 0.5f + (leg.Height / 100f - 0.5f) * 1.18f + Range(-spread, spread);
        if (dart) target = start < 0.5f ? Range(0.66f, 0.96f) : Range(0.04f, 0.34f);

        // Let fish rest at their preferred depths. Limit repeated visits to
        // the same edge without forcing a stop in the middle after each trip.
        if (start < 0.34f) leaveBottomUntil = departure + Range(1.6f, 2.4f);
        if (start > 0.66f) leaveTopUntil = departure + Range(1.6f, 2.4f);
        bool avoidBottom = departure < leaveBottomUntil;
        bool avoidTop = departure < leaveTopUntil;
        bool detour = (avoidBottom && target < 0.37f) || (avoidTop && target > 0.63f);
        if (detour && !resting)
            target = Range(avoidBottom ? 0.39f : 0.09f, avoidTop ? 0.61f : 0.91f);

        target = Math.Clamp(target, 0.04f, 0.96f);
        if (resting)
        {
            // Rest near the species' preferred height, clear of a parked bar at either stop.
            target = Math.Clamp(target, Range(0.31f, 0.335f), Range(0.665f, 0.69f));
        }
        float distance = Math.Abs(target - start);
        float pace = Math.Clamp(leg.Duration / 100f, 0.22f, 1.4f);
        float duration = (pace * 0.48f + distance * 0.85f) * Range(0.78f, 1.22f);
        duration *= dart ? 0.54f : 1.14f - difficulty * 0.32f;
        if (start < 0.34f || target < 0.34f || start > 0.66f || target > 0.66f) duration = Math.Min(duration, 0.76f);
        arrival = departure + Math.Max(duration, distance / (0.75f + difficulty * 0.85f));
        if (resting)
        {
            // Movement time is scaled by FishSpeed. Keep fatigue in real gameplay seconds.
            float restSeconds = 2f + (1f - difficulty) * 1.5f + Range(0f, 0.3f);
            nextMove = arrival + restSeconds * speed;
            restAfter = nextMove + ActiveDuration();
            return;
        }

        float pause = Range(0.12f, 0.56f - difficulty * 0.29f);
        if (detour || dart) pause *= 0.25f;
        else if (target < 0.34f || target > 0.66f) pause *= 1.4f;
        nextMove = arrival + pause;
    }
}
