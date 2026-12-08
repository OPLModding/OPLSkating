using System;

namespace OPLSkating;

internal static class SprintFatigue
{
    public static float Advance(float fatigue, bool building, float deltaTime, float buildSeconds, float recoverySeconds)
    {
        float change = building ? deltaTime / buildSeconds : -deltaTime / recoverySeconds;
        return Math.Max(0f, Math.Min(1f, fatigue + change));
    }

    public static float SpeedLimit(float fatigue, float groundSpeedCap, float minimumSpeedFraction)
    {
        return groundSpeedCap * (1f - (1f - minimumSpeedFraction) * fatigue);
    }
}
