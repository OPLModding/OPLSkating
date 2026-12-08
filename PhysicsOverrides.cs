using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace OPLSkating;

internal static class PhysicsOverrides
{
    private sealed class Snapshot
    {
        public PlayerBody Body;
        public Movement Movement;
        public readonly Dictionary<FieldInfo, float> BodyValues = new Dictionary<FieldInfo, float>();
        public readonly Dictionary<FieldInfo, float> MovementValues = new Dictionary<FieldInfo, float>();
    }

    private static readonly Dictionary<EntityId, Snapshot> Originals = new Dictionary<EntityId, Snapshot>();

    public static void Apply(PlayerBody body)
    {
        if (body == null || body.Player == null) return;
        if (body.Player.Role == PlayerRole.Goalie || body.Player.IsReplay)
        {
            Restore(body);
            return;
        }
        if (body.Movement == null || Originals.ContainsKey(body.GetEntityId())) return;
        var snapshot = new Snapshot { Body = body, Movement = body.Movement };
        Originals.Add(body.GetEntityId(), snapshot);
        Set(body, snapshot.BodyValues, "tackleSpeedThreshold", Plugin.Physics.TackleSpeedThreshold);
        Set(body, snapshot.BodyValues, "tackleForceThreshold", Plugin.Physics.TackleForceThreshold);
        Set(body, snapshot.BodyValues, "tackleBounceMaximumMagnitude", Plugin.Physics.TackleBounceMax);
        Set(body, snapshot.BodyValues, "tackleForceMultiplier", Plugin.Physics.TackleForceMultiplier);
        ApplyValues(body, snapshot.BodyValues, Plugin.Settings.PlayerBodyOverrides);
        ApplyValues(body.Movement, snapshot.MovementValues, Plugin.Settings.MovementOverrides);
    }

    private static void ApplyValues(object target, Dictionary<FieldInfo, float> originals, Dictionary<string, float?> values)
    {
        foreach (var pair in values)
            if (pair.Value.HasValue) Set(target, originals, pair.Key, pair.Value.Value);
    }

    private static void Set(object target, Dictionary<FieldInfo, float> originals, string name, float value)
    {
        FieldInfo field = AccessTools.Field(target.GetType(), name);
        if (!originals.ContainsKey(field)) originals.Add(field, (float)field.GetValue(target));
        field.SetValue(target, value);
    }

    public static void Forget(PlayerBody body)
    {
        if (body != null) Originals.Remove(body.GetEntityId());
    }

    public static void Restore(PlayerBody body)
    {
        if (body != null && Originals.TryGetValue(body.GetEntityId(), out Snapshot snapshot))
        {
            Restore(snapshot);
            Originals.Remove(body.GetEntityId());
        }
    }

    private static void Restore(Snapshot snapshot)
    {
        if (snapshot.Body != null)
            foreach (var pair in snapshot.BodyValues) pair.Key.SetValue(snapshot.Body, pair.Value);
        if (snapshot.Movement != null)
            foreach (var pair in snapshot.MovementValues) pair.Key.SetValue(snapshot.Movement, pair.Value);
    }

    public static void RestoreAll()
    {
        foreach (Snapshot snapshot in Originals.Values) Restore(snapshot);
        Originals.Clear();
    }
}
