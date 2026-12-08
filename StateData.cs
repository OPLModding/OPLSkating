using UnityEngine;

namespace OPLSkating;

public struct StateData
{
    public bool applied;

    public bool isCarving;

    public bool isVanillaSliding;

    public bool left;

    public bool right;

    public bool rawLeft;

    public bool rawRight;

    public bool rawSlide;

    public Vector2 rawMove;

    public float latSpeed;

    public RhythmTracker rhythm;
}
