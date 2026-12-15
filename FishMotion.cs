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
    private float start = 0.5f, target = 0.5f;
    private float departure, arrival, nextMove, leaveBottomUntil, leaveTopUntil;

    internal FishMotion(SpeciesProfile profile, int seed)
    {
        this.profile = profile;
        random = new Random(seed);
        difficulty = profile.Rating / 100f;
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
        bool dart = random.NextDouble() < difficulty * difficulty * 0.32f;
        target = leg.Height / 100f + Range(-spread, spread);
        if (dart) target = start < 0.5f ? Range(0.66f, 0.96f) : Range(0.04f, 0.34f);

        // Alternate excursions to either edge with time in open water.
        if (start < 0.34f)
        {
            target = Range(0.48f, 0.74f + difficulty * 0.17f);
            leaveBottomUntil = departure + Range(1.8f, 2.8f);
        }
        else if (start > 0.66f)
        {
            target = Range(0.26f - difficulty * 0.17f, 0.52f);
            leaveTopUntil = departure + Range(1.8f, 2.8f);
        }
        else if (departure < leaveTopUntil && target > 0.57f)
            target = Range(0.39f, 0.57f);
        else if (departure < leaveBottomUntil && target < 0.43f)
            target = Range(0.43f, 0.61f);

        target = Math.Clamp(target, 0.04f, 0.96f);
        float distance = Math.Abs(target - start);
        float pace = Math.Clamp(leg.Duration / 100f, 0.22f, 1.4f);
        float duration = (pace * 0.48f + distance * 0.85f) * Range(0.78f, 1.22f);
        duration *= dart ? 0.54f : 1.14f - difficulty * 0.32f;
        if (start < 0.34f || target < 0.34f || start > 0.66f || target > 0.66f) duration = Math.Min(duration, 0.76f);
        arrival = departure + Math.Max(duration, distance / (0.75f + difficulty * 0.85f));
        float pause = Range(0f, 0.44f - difficulty * 0.32f);
        nextMove = arrival + (target < 0.34f || target > 0.66f ? pause * 0.35f : pause);
    }
}
