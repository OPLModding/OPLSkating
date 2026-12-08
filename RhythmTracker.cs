using UnityEngine;

namespace OPLSkating;

public struct RhythmTracker
{
    public float timeSinceLastSwitch;

    public int lastDirection;

    public bool isBoostActive;

    public float boostQuality;

    public Vector3 lastInjectedVector;

    public bool prevLeft;

    public bool prevRight;

    public float residualThrust;

    public bool wasVanillaSliding;

    public float lastYaw;

    public Vector3 lastFrameVelocity;

    public bool initializedTackle;

    public float timeSinceSlide;

    public int staminaTick;

    public float lateralChargeTime;

    public int lateralHoldDirection;

    public float recentPeakSpeed;

    public float lastBodyHitTime;
    public float sprintFatigue;
}
