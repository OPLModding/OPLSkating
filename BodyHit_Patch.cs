using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace OPLSkating;

[HarmonyPatch(typeof(PlayerBody), "OnCollisionEnter")]
public static class BodyHit_Patch
{
    [HarmonyPostfix]
    public static void Postfix(PlayerBody __instance, Collision collision)
    {
        if (!(__instance == null) && collision != null && !(collision.gameObject == null) && !(NetworkManager.Singleton == null) && NetworkManager.Singleton.IsServer && collision.gameObject.TryGetComponent<PlayerBody>(out var component) && !(component == __instance))
        {
            Mark(__instance);
            Mark(component);
        }
    }

    private static void Mark(PlayerBody b)
    {
        if (!(b == null) && !(b.NetworkObject == null))
        {
            ulong networkObjectId = b.NetworkObjectId;
            if (FixedUpdate_Patch.RhythmStates.TryGetValue(networkObjectId, out var value))
            {
                value.lastBodyHitTime = Time.fixedTime;
                FixedUpdate_Patch.RhythmStates[networkObjectId] = value;
            }
        }
    }
}
