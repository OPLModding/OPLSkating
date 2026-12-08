using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace OPLSkating;

public static class BodyContacts
{
    private static readonly Dictionary<EntityId, EntityId> ColliderOwner = new Dictionary<EntityId, EntityId>();

    private static readonly Dictionary<EntityId, Vector3> Vel = new Dictionary<EntityId, Vector3>();

    private static readonly Dictionary<EntityId, Vector3> Pos = new Dictionary<EntityId, Vector3>();

    private static readonly Dictionary<EntityId, bool> Down = new Dictionary<EntityId, bool>();

    private static bool _enabled;
    private static readonly object SnapshotLock = new object();
    private static readonly Dictionary<Collider, bool> OriginalContactFlags = new Dictionary<Collider, bool>();
    private static readonly List<BodyContactRecorder> Recorders = new List<BodyContactRecorder>();

    public static void Enable()
    {
        lock (SnapshotLock)
        {
            if (!_enabled)
            {
                Physics.ContactModifyEvent += OnContactModify;
                Physics.ContactModifyEventCCD += OnContactModify;
                _enabled = true;
            }
        }
    }

    public static void Disable()
    {
        lock (SnapshotLock)
        {
            if (_enabled)
            {
                Physics.ContactModifyEvent -= OnContactModify;
                Physics.ContactModifyEventCCD -= OnContactModify;
                _enabled = false;
                foreach (var pair in OriginalContactFlags)
                    if (pair.Key != null) pair.Key.hasModifiableContacts = pair.Value;
                OriginalContactFlags.Clear();
                foreach (var recorder in Recorders)
                {
                    if (recorder == null) continue;
                    recorder.enabled = false;
                    Object.Destroy(recorder);
                }
                Recorders.Clear();
                ColliderOwner.Clear();
                Vel.Clear();
                Pos.Clear();
                Down.Clear();
            }
        }
    }

    public static void Track(PlayerBody b)
    {
        lock (SnapshotLock)
        {
            if (b == null || b.Rigidbody == null)
            {
                return;
            }
            EntityId instanceID = b.GetEntityId();
            if (!Vel.ContainsKey(instanceID))
            {
                Collider[] componentsInChildren = b.GetComponentsInChildren<Collider>(includeInactive: true);
                foreach (Collider collider in componentsInChildren)
                {
                    if (!(collider == null) && !collider.isTrigger && !(collider.attachedRigidbody != b.Rigidbody))
                    {
                        OriginalContactFlags[collider] = collider.hasModifiableContacts;
                        collider.hasModifiableContacts = true;
                        ColliderOwner[collider.GetEntityId()] = instanceID;
                    }
                }
                if (b.GetComponent<BodyContactRecorder>() == null)
                {
                    var recorder = b.gameObject.AddComponent<BodyContactRecorder>();
                    recorder.Body = b;
                    Recorders.Add(recorder);
                }
            }
            Vel[instanceID] = b.Rigidbody.linearVelocity;
            Pos[instanceID] = b.Rigidbody.position;
            Down[instanceID] = b.HasFallen;
        }
    }

    public static void Forget(PlayerBody b)
    {
        lock (SnapshotLock)
        {
            if (b == null)
            {
                return;
            }
            EntityId instanceID = b.GetEntityId();
            Vel.Remove(instanceID);
            Pos.Remove(instanceID);
            Down.Remove(instanceID);
            Collider[] componentsInChildren = b.GetComponentsInChildren<Collider>(includeInactive: true);
            foreach (Collider collider in componentsInChildren)
            {
                if (collider != null)
                {
                    ColliderOwner.Remove(collider.GetEntityId());
                    if (OriginalContactFlags.TryGetValue(collider, out bool original))
                    {
                        collider.hasModifiableContacts = original;
                        OriginalContactFlags.Remove(collider);
                    }
                }
            }
        }
    }

    public static bool TryGetSnapshot(PlayerBody b, out Vector3 vel)
    {
        lock (SnapshotLock)
        {
            vel = Vector3.zero;
            return b != null && Vel.TryGetValue(b.GetEntityId(), out vel);
        }
    }

    public static bool IsRearBump(Vector3 vVictim, Vector3 dirRammerToVictim)
    {
        if (!Plugin.Physics.RearBumpTransfer)
        {
            return false;
        }
        vVictim.y = 0f;
        float magnitude = vVictim.magnitude;
        if (magnitude < Plugin.Physics.RearBumpMinSpeed)
        {
            return false;
        }
        return Vector3.Dot(vVictim / magnitude, dirRammerToVictim) >= Plugin.Physics.RearBumpDot;
    }

    public static bool InContact(PlayerBody b)
    {
        BodyContactRecorder bodyContactRecorder = ((b != null) ? b.GetComponent<BodyContactRecorder>() : null);
        return bodyContactRecorder != null && Time.fixedTime - bodyContactRecorder.LastContactTime <= Time.fixedDeltaTime * Plugin.Physics.ContactGraceTicks;
    }

    private static void OnContactModify(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs)
    {
        lock (SnapshotLock)
        {
            if (!_enabled || !Plugin.IsEnabled || !Plugin.Physics.SoftenBodyHits)
            {
                return;
            }
            try
            {
                for (int i = 0; i < pairs.Length; i++)
                {
                    ModifiableContactPair modifiableContactPair = pairs[i];
                    if (!ColliderOwner.TryGetValue(modifiableContactPair.colliderEntityId, out var value) || !ColliderOwner.TryGetValue(modifiableContactPair.otherColliderEntityId, out var value2) || value == value2 || modifiableContactPair.contactCount == 0 || !Vel.TryGetValue(value, out var value3) || !Vel.TryGetValue(value2, out var value4) || !Pos.TryGetValue(value, out var value5) || !Pos.TryGetValue(value2, out var value6))
                    {
                        continue;
                    }
                    Vector3 vector = value6 - value5;
                    vector.y = 0f;
                    if (vector.sqrMagnitude < 1E-06f)
                    {
                        continue;
                    }
                    vector.Normalize();
                    value3.y = 0f;
                    value4.y = 0f;
                    float num = Vector3.Dot(value3, vector);
                    float num2 = Vector3.Dot(value4, -vector);
                    float num3 = num - num2;
                    float b = num + num2;
                    float num4 = Mathf.Min(Mathf.Abs(num3), b);
                    float num5 = Mathf.Clamp01((num4 - Plugin.Physics.RamSpeedMargin) / Mathf.Max(0.01f, Plugin.Physics.RamSpeedFull - Plugin.Physics.RamSpeedMargin));
                    Down.TryGetValue(value, out var value7);
                    Down.TryGetValue(value2, out var value8);
                    if (value7 != value8 && (value7 ? num : num2) >= Plugin.Physics.DiveTripSpeed)
                    {
                        continue;
                    }
                    if (value7 != value8)
                    {
                        float num6 = Mathf.Clamp(Plugin.Physics.FallenHitInverseMass, 0.02f, 1f);
                        ModifiableMassProperties massProperties = modifiableContactPair.massProperties;
                        if (value7)
                        {
                            massProperties.inverseMassScale = 1f;
                            massProperties.otherInverseMassScale = num6;
                            massProperties.otherInverseInertiaScale = 0f;
                        }
                        else
                        {
                            massProperties.inverseMassScale = num6;
                            massProperties.inverseInertiaScale = 0f;
                            massProperties.otherInverseMassScale = 1f;
                        }
                        modifiableContactPair.massProperties = massProperties;
                        for (int j = 0; j < modifiableContactPair.contactCount; j++)
                        {
                            modifiableContactPair.SetBounciness(j, 0f);
                            modifiableContactPair.SetStaticFriction(j, 0f);
                            modifiableContactPair.SetDynamicFriction(j, 0f);
                        }
                        continue;
                    }
                    if (num5 > 0f && ((num3 > 0f) ? IsRearBump(value4, vector) : IsRearBump(value3, -vector)))
                    {
                        num5 = 0f;
                    }
                    if (num5 > 0f)
                    {
                        float num7 = Mathf.Lerp(1f, Mathf.Clamp(Plugin.Physics.RammedInverseMass, 0.05f, 1f), num5);
                        ModifiableMassProperties massProperties2 = modifiableContactPair.massProperties;
                        if (num3 > 0f)
                        {
                            massProperties2.inverseMassScale = 1f;
                            massProperties2.otherInverseMassScale = num7;
                        }
                        else
                        {
                            massProperties2.inverseMassScale = num7;
                            massProperties2.otherInverseMassScale = 1f;
                        }
                        modifiableContactPair.massProperties = massProperties2;
                    }
                }
            }
            catch
            {
            }
        }
    }
}
