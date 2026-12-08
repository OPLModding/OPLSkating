using System;
using System.Reflection;
using HarmonyLib;

namespace OPLSkating;

// Puck now publishes scalar getters. Mutations must reach the original network variables.
internal static class BodyState
{
    private static readonly FieldInfo StaminaField = AccessTools.Field(typeof(PlayerBody), "stamina");
    private static readonly FieldInfo SpeedField = AccessTools.Field(typeof(PlayerBody), "speed");

    public static CompressedNetworkVariable<float, byte> Stamina(PlayerBody body)
        => (CompressedNetworkVariable<float, byte>)StaminaField.GetValue(body);
    public static CompressedNetworkVariable<float, byte> Speed(PlayerBody body)
        => (CompressedNetworkVariable<float, byte>)SpeedField.GetValue(body);
}

internal static class GameCompatibility
{
    public static void Validate(SkatingConfig config)
    {
        RequireMethod(typeof(PlayerBody), "FixedUpdate", Type.EmptyTypes);
        RequireMethod(typeof(PlayerBody), "OnCollisionEnter", new[] { typeof(UnityEngine.Collision) });
        RequireMethod(typeof(PlayerBody), "OnDestroy", Type.EmptyTypes);
        RequireMethod(typeof(PlayerBody), "Dash", new[] { typeof(float) });
        RequireMethod(typeof(PlayerInput), "UpdateInputs", Type.EmptyTypes);
        RequireField(typeof(PlayerBody), "stamina", typeof(CompressedNetworkVariable<float, byte>));
        RequireField(typeof(PlayerBody), "speed", typeof(CompressedNetworkVariable<float, byte>));
        foreach (string field in config.MovementOverrides.Keys) RequireField(typeof(Movement), field, typeof(float));
        foreach (string field in config.PlayerBodyOverrides.Keys) RequireField(typeof(PlayerBody), field, typeof(float));
        foreach (string field in new[] { "tackleSpeedThreshold", "tackleForceThreshold", "tackleForceMultiplier", "tackleBounceMaximumMagnitude" })
            RequireField(typeof(PlayerBody), field, typeof(float));
    }

    private static void RequireMethod(Type type, string name, Type[] arguments)
    {
        if (AccessTools.DeclaredMethod(type, name, arguments) == null)
            throw new MissingMethodException(type.FullName, name);
    }

    private static void RequireField(Type type, string name, Type expected)
    {
        FieldInfo field = AccessTools.Field(type, name);
        if (field == null || field.FieldType != expected)
            throw new MissingFieldException(type.FullName, name + " (" + expected.Name + ")");
    }
}
