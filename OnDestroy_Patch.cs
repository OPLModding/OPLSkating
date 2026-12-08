using HarmonyLib;

namespace OPLSkating;

[HarmonyPatch(typeof(PlayerBody), "OnDestroy")]
public static class OnDestroy_Patch
{
    [HarmonyPrefix]
    public static void Prefix(PlayerBody __instance)
    {
        if (__instance != null)
        {
            FixedUpdate_Patch.RhythmStates.Remove(__instance.NetworkObjectId);
            BodyContacts.Forget(__instance);
            Separation.Forget(__instance);
            PhysicsOverrides.Forget(__instance);
        }
    }
}
