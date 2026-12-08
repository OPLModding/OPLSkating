using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem.Controls;

namespace OPLSkating;

[HarmonyPatch(typeof(PlayerInput), "UpdateInputs")]
public static class UpdateInputs_Patch
{
    private static bool IsComboPressed(List<ButtonControl> controls)
        => controls.Count > 0 && controls.All(control => control != null && control.isPressed);

    [HarmonyPostfix]
    public static void Postfix(PlayerInput __instance)
    {
        if (!__instance.IsOwner) return;
        bool active = Plugin.IsEnabled && Plugin.IsServerModded && __instance.Player != null &&
            __instance.Player.Role != PlayerRole.Goalie && !GlobalStateManager.UIState.IsGameInputBlocked;
        if (!active)
        {
            __instance.LateralLeftInput.ClientValue = false;
            __instance.LateralRightInput.ClientValue = false;
            return;
        }

        bool carve = IsComboPressed(Plugin.CarveCtrls);
        bool grounded = __instance.Player.PlayerBody != null && __instance.Player.PlayerBody.IsGrounded;
        if (carve && grounded)
        {
            __instance.SlideInput.ClientValue = true;
            __instance.LateralLeftInput.ClientValue = true;
            __instance.LateralRightInput.ClientValue = true;
            __instance.MoveInput.ClientValue = new Vector2(__instance.MoveInput.ClientValue.x, 0f);
        }
        else
        {
            __instance.LateralLeftInput.ClientValue = !__instance.SlideInput.ClientValue && IsComboPressed(Plugin.LeftCtrls);
            __instance.LateralRightInput.ClientValue = !__instance.SlideInput.ClientValue && IsComboPressed(Plugin.RightCtrls);
        }
    }
}

[HarmonyPatch(typeof(PlayerBody), "Dash", new[] { typeof(float) })]
public static class NativeDashSuppression_Patch
{
    [HarmonyPrefix]
    public static bool Prefix(PlayerBody __instance)
    {
        return !Plugin.IsEnabled || !Plugin.IsServerModded || __instance.Player == null ||
            __instance.Player.Role == PlayerRole.Goalie;
    }
}
