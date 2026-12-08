using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace OPLSkating;

[HarmonyPatch(typeof(PlayerBody), "FixedUpdate")]
public static class FixedUpdate_Patch
{
    internal static readonly Dictionary<ulong, RhythmTracker> RhythmStates = new Dictionary<ulong, RhythmTracker>();

    private static readonly FieldInfo F_BaseForwardSpeed = AccessTools.Field(typeof(Movement), "maxForwardsSpeed");

    private static readonly FieldInfo F_SprintForwardSpeed = AccessTools.Field(typeof(Movement), "maxForwardsSprintSpeed");

    private static readonly FieldInfo F_BaseBackwardSpeed = AccessTools.Field(typeof(Movement), "maxBackwardsSpeed");

    private static readonly FieldInfo F_SprintBackwardSpeed = AccessTools.Field(typeof(Movement), "maxBackwardsSprintSpeed");

    private static readonly FieldInfo F_ForwardsAcceleration = AccessTools.Field(typeof(Movement), "forwardsAcceleration");

    private static readonly FieldInfo F_BackwardsAcceleration = AccessTools.Field(typeof(Movement), "backwardsAcceleration");

    private static readonly FieldInfo F_BackwardsSprintAcceleration = AccessTools.Field(typeof(Movement), "backwardsSprintAcceleration");

    private static readonly FieldInfo F_BackwardsSprintOverspeedAcceleration = AccessTools.Field(typeof(Movement), "backwardsSprintOverspeedAcceleration");

    private static float UpdateSprintFatigue(ref RhythmTracker rhythm, bool sprinting, bool grounded, float speed)
    {
        bool building = sprinting && grounded &&
            speed >= Plugin.Physics.GlobalMaxGroundSpeed * Plugin.Physics.SprintFatigueThreshold;
        rhythm.sprintFatigue = SprintFatigue.Advance(rhythm.sprintFatigue, building, Time.fixedDeltaTime,
            Plugin.Physics.SprintFatigueBuildSeconds, Plugin.Physics.SprintFatigueRecoverySeconds);
        return SprintFatigue.SpeedLimit(rhythm.sprintFatigue, Plugin.Physics.GlobalMaxGroundSpeed,
            Plugin.Physics.SprintFatigueMinSpeedFraction);
    }

    private static float GetF(FieldInfo f, Movement m, float fallback)
    {
        return (f != null && m != null) ? ((float)f.GetValue(m)) : fallback;
    }

    [HarmonyPrefix]
    public static void Prefix(PlayerBody __instance, out StateData __state)
    {
        __state = default(StateData);
        if (!Plugin.IsEnabled || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || __instance == null || __instance.Rigidbody == null || __instance.Rigidbody.isKinematic || !__instance.gameObject.activeInHierarchy || __instance.Movement == null || __instance.NetworkObject == null || !__instance.NetworkObject.IsSpawned || __instance.Player == null || __instance.Player.PlayerInput == null)
        {
            return;
        }
        PhysicsOverrides.Apply(__instance);
        if (__instance.Player.Role == PlayerRole.Goalie || __instance.Player.IsReplay)
        {
            BodyContacts.Forget(__instance);
            RhythmStates.Remove(__instance.NetworkObjectId);
            Separation.Forget(__instance);
            return;
        }
        PlayerInput playerInput = __instance.Player.PlayerInput;
        ulong networkObjectId = __instance.NetworkObjectId;
        playerInput.ExtendLeftInput.ServerValue = false;
        playerInput.ExtendRightInput.ServerValue = false;
        if (!RhythmStates.TryGetValue(networkObjectId, out var value))
        {
            value = new RhythmTracker
            {
                timeSinceLastSwitch = 10f,
                lastDirection = 0,
                lastInjectedVector = Vector3.zero,
                prevLeft = false,
                prevRight = false,
                residualThrust = 0f,
                wasVanillaSliding = false,
                lastYaw = __instance.transform.eulerAngles.y,
                lastFrameVelocity = Vector3.zero,
                initializedTackle = false,
                timeSinceSlide = 10f,
                staminaTick = 0,
                lateralChargeTime = 0f,
                lateralHoldDirection = 0,
                recentPeakSpeed = 0f,
                lastBodyHitTime = -10f
            };
        }
        __state.rhythm = value;
        bool flag = Convert.ToBoolean(playerInput.LateralLeftInput.ServerValue);
        bool flag2 = Convert.ToBoolean(playerInput.LateralRightInput.ServerValue);
        __state.rawLeft = flag;
        __state.rawRight = flag2;
        __state.rawSlide = Convert.ToBoolean(playerInput.SlideInput.ServerValue);
        __state.rawMove = playerInput.MoveInput.ServerValue;
        __state.applied = true;
        playerInput.LateralLeftInput.ServerValue = false;
        playerInput.LateralRightInput.ServerValue = false;
        bool flag3 = Convert.ToBoolean(__instance.IsGrounded);
        __state.isCarving = __state.rawSlide && flag && flag2 && flag3;
        __state.isVanillaSliding = __state.rawSlide && !__state.isCarving;
        if (__state.isCarving && BodyState.Stamina(__instance).Value <= Plugin.Physics.MinimumMechanicStamina)
        {
            __state.isCarving = false;
            playerInput.SlideInput.ServerValue = false;
            __state.isVanillaSliding = __state.rawSlide;
        }
        if (__state.isCarving || __state.isVanillaSliding)
        {
            __state.left = false;
            __state.right = false;
            if (__state.isCarving)
            {
                playerInput.MoveInput.ServerValue = new Vector2(playerInput.MoveInput.ServerValue.x, 0f);
            }
        }
        else
        {
            __state.left = flag;
            __state.right = flag2;
        }
        Quaternion quaternion = Quaternion.Euler(0f, __instance.transform.eulerAngles.y, 0f);
        Vector3 vector = quaternion * Vector3.right;
        float y = __instance.transform.eulerAngles.y;
        float num = Mathf.DeltaAngle(value.lastYaw, y);
        Quaternion quaternion2 = Quaternion.Euler(0f, value.lastYaw, 0f);
        Vector3 vector2 = quaternion2 * Vector3.forward;
        value.lastYaw = y;
        __state.rhythm = value;
        if (flag3 && !__state.isVanillaSliding)
        {
            Vector3 linearVelocity = __instance.Rigidbody.linearVelocity;
            Vector3 vector3 = new Vector3(linearVelocity.x, 0f, linearVelocity.z);
            if (vector3.sqrMagnitude > 0.1f && Mathf.Abs(num) > 0.001f)
            {
                float num2 = Vector3.Dot(vector3, vector2);
                Vector3 vector4 = vector2 * num2;
                Vector3 vector5 = vector3 - vector4;
                Quaternion quaternion3 = Quaternion.Euler(0f, num, 0f);
                Vector3 vector6 = quaternion3 * vector4;
                float t = Mathf.InverseLerp(Plugin.Physics.EdgeworkScrubDeadZone, Plugin.Physics.EdgeworkFullScrubAngle, Mathf.Abs(num));
                float num3 = Mathf.Lerp(1f, Plugin.Physics.EdgeworkMinSpeedRetention, t);
                vector6 *= num3;
                Vector3 vector7 = vector6 + vector5;
                __instance.Rigidbody.linearVelocity = new Vector3(vector7.x, linearVelocity.y, vector7.z);
            }
            __state.latSpeed = Vector3.Dot(__instance.Rigidbody.linearVelocity, vector);
            __instance.Rigidbody.linearVelocity -= vector * __state.latSpeed;
        }
        else
        {
            __state.latSpeed = 0f;
        }
    }

    private static void ReturnStrippedLateral(PlayerBody body, ref StateData st)
    {
        if (!(body == null) && !(body.Rigidbody == null) && !body.Rigidbody.isKinematic && !(Mathf.Abs(st.latSpeed) < 1E-05f))
        {
            Vector3 vector = Quaternion.Euler(0f, body.transform.eulerAngles.y, 0f) * Vector3.right;
            body.Rigidbody.linearVelocity += vector * st.latSpeed;
            st.latSpeed = 0f;
        }
    }

    private static void RestoreInputs(PlayerBody body, StateData state)
    {
        PlayerInput input = body != null && body.Player != null ? body.Player.PlayerInput : null;
        if (input == null) return;
        input.LateralLeftInput.ServerValue = state.rawLeft;
        input.LateralRightInput.ServerValue = state.rawRight;
        input.SlideInput.ServerValue = state.rawSlide;
        input.MoveInput.ServerValue = state.rawMove;
    }

    [HarmonyFinalizer]
    public static Exception Finalizer(PlayerBody __instance, StateData __state, Exception __exception)
    {
        if (__exception != null && __state.applied)
        {
            RestoreInputs(__instance, __state);
            ReturnStrippedLateral(__instance, ref __state);
        }
        return __exception;
    }

    [HarmonyPostfix]
    public static void Postfix(PlayerBody __instance, ref StateData __state)
    {
        if (!__state.applied) return;
        RestoreInputs(__instance, __state);
        if (__instance == null || __instance.Rigidbody == null || __instance.Rigidbody.isKinematic || !__instance.gameObject.activeInHierarchy || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || __instance.Player == null || __instance.Player.Role == PlayerRole.Goalie)
        {
            ReturnStrippedLateral(__instance, ref __state);
            return;
        }
        ulong networkObjectId = __instance.NetworkObjectId;
        if (!__instance.NetworkObject.IsSpawned)
        {
            ReturnStrippedLateral(__instance, ref __state);
            RhythmStates.Remove(networkObjectId);
            return;
        }
        BodyContacts.Track(__instance);
        PlayerInput playerInput = __instance.Player.PlayerInput;
        RhythmTracker rhythm = __state.rhythm;
        if (__state.rawSlide)
        {
            rhythm.timeSinceSlide = 0f;
        }
        else
        {
            rhythm.timeSinceSlide += Time.fixedDeltaTime;
        }
        rhythm.staminaTick++;
        bool flag = rhythm.staminaTick >= Plugin.Physics.StaminaUpdateTicks;
        float num = Plugin.Physics.StaminaUpdateTicks;
        if (playerInput != null)
        {
            playerInput.LateralLeftInput.ServerValue = __state.rawLeft;
            playerInput.LateralRightInput.ServerValue = __state.rawRight;
            playerInput.SlideInput.ServerValue = __state.rawSlide;
            playerInput.MoveInput.ServerValue = __state.rawMove;
        }
        Rigidbody rigidbody = __instance.Rigidbody;
        float turnMultiplier = __instance.Movement.TurnMultiplier;
        Quaternion quaternion = Quaternion.Euler(0f, __instance.transform.eulerAngles.y, 0f);
        Vector3 vector = quaternion * Vector3.right;
        Vector3 vector2 = quaternion * Vector3.forward;
        if (__instance.HasSlipped || __instance.HasFallen)
        {
            UpdateSprintFatigue(ref rhythm, false, false, 0f);
            ReturnStrippedLateral(__instance, ref __state);
            rhythm.lastInjectedVector = Vector3.zero;
            rhythm.wasVanillaSliding = false;
            if (flag)
            {
                rhythm.staminaTick = 0;
            }
            RhythmStates[networkObjectId] = rhythm;
            return;
        }
        if (__state.isVanillaSliding)
        {
            rhythm.wasVanillaSliding = true;
        }
        if (Convert.ToBoolean(__instance.IsGrounded))
        {
            bool value = __instance.IsSprinting;
            bool flag2 = Vector3.Dot(rigidbody.linearVelocity, vector2) >= -Plugin.Physics.ForwardDirectionTolerance;
            float num2 = ((F_BaseForwardSpeed != null) ? ((float)F_BaseForwardSpeed.GetValue(__instance.Movement)) : 7.5f);
            float num3 = ((F_SprintForwardSpeed != null) ? ((float)F_SprintForwardSpeed.GetValue(__instance.Movement)) : 8.75f);
            float num4 = ((F_BaseBackwardSpeed != null) ? ((float)F_BaseBackwardSpeed.GetValue(__instance.Movement)) : 7.5f);
            float num5 = ((F_SprintBackwardSpeed != null) ? ((float)F_SprintBackwardSpeed.GetValue(__instance.Movement)) : 8.75f);
            float num6 = ((F_ForwardsAcceleration != null) ? ((float)F_ForwardsAcceleration.GetValue(__instance.Movement)) : 2f);
            float num7 = ((F_BackwardsAcceleration != null) ? ((float)F_BackwardsAcceleration.GetValue(__instance.Movement)) : 1.8f);
            float num8 = (flag2 ? num2 : num4);
            float num9 = (flag2 ? num3 : num5);
            float num10 = (flag2 ? num6 : num7);
            Vector3 linearVelocity = rigidbody.linearVelocity;
            Vector3 flatVel = new Vector3(linearVelocity.x, 0f, linearVelocity.z);
            float num11 = flatVel.magnitude;
            Vector3 lhs = rhythm.lastFrameVelocity - rhythm.lastInjectedVector;
            float magnitude = new Vector3(lhs.x, 0f, lhs.z).magnitude;
            BodyContactRecorder component = __instance.GetComponent<BodyContactRecorder>();
            if ((!(component != null) || !(Time.fixedTime - component.LastRearBumpTime < Plugin.Physics.RearBumpSpikeGraceTime)) && num11 > num9 && num11 > magnitude + Plugin.Physics.MaxVelocitySpikePerFrame)
            {
                num11 = Mathf.Max(num9, magnitude);
                flatVel = flatVel.normalized * num11;
            }
            bool flag3 = __instance.IsStopping || __state.isVanillaSliding;
            bool flag4 = Time.fixedTime - rhythm.lastBodyHitTime < Plugin.Physics.BodyHitNoRestoreTime || BodyContacts.InContact(__instance);
            if (!flag3 && !flag4 && magnitude > num8 && flag2 && num11 < magnitude - Plugin.Physics.VelocityRestoreTolerance && num11 > Plugin.Physics.VelocityRestoreMinSpeed)
            {
                Vector3 normalized = new Vector3(lhs.x, 0f, lhs.z).normalized;
                Vector3 normalized2 = flatVel.normalized;
                if (Vector3.Dot(normalized2, normalized) > Plugin.Physics.VelocityRestoreAlignment)
                {
                    flatVel = normalized2 * magnitude;
                    num11 = magnitude;
                }
            }
            float num12 = Vector3.Dot(rhythm.lastInjectedVector, vector2);
            float y = __state.rawMove.y;
            if (y >= 0f)
            {
                if (num12 > 0.0001f)
                {
                    flatVel -= vector2 * num12;
                }
            }
            else if (num12 < -0.0001f)
            {
                flatVel -= vector2 * num12;
            }
            bool flag5 = !__state.isCarving && !__state.isVanillaSliding && Mathf.Abs(__state.rawMove.y) > Plugin.Physics.ActiveInputDeadZone;
            if (flag5 && !value)
            {
                float y2 = __state.rawMove.y;
                float num13 = Vector3.Dot(flatVel, vector2);
                if (num13 * Mathf.Sign(y2) < -Plugin.Physics.BrakingDirectionThreshold)
                {
                    float num14 = num10 * Plugin.Physics.DirectionalBrakeMultiplier * Mathf.Abs(y2);
                    flatVel += vector2 * (num14 * Mathf.Sign(y2)) * Time.fixedDeltaTime;
                }
                else if (num13 * Mathf.Sign(y2) >= -Plugin.Physics.AccelerationDirectionTolerance && num13 * Mathf.Sign(y2) < num8)
                {
                    float p = ((y2 > 0f) ? Plugin.Physics.SkaterForwardCurve : Plugin.Physics.SkaterBackwardCurve);
                    float num15 = Mathf.Clamp01(Mathf.Max(0f, num13 * Mathf.Sign(y2)) / num8);
                    float num16 = Plugin.Physics.ExplosiveStartMultiplier;
                    if (rhythm.timeSinceSlide < Plugin.Physics.PostSlideStartDelay)
                    {
                        num16 = 1f;
                    }
                    float num17 = num10 * (num16 - 1f);
                    float num18 = num17 * Mathf.Pow(1f - num15, p) * Mathf.Abs(y2);
                    flatVel += vector2 * (num18 * Mathf.Sign(y2)) * Time.fixedDeltaTime;
                }
            }
            if (flag5 && value)
            {
                float y3 = __state.rawMove.y;
                float num19 = Vector3.Dot(flatVel, vector2);
                if (num19 * Mathf.Sign(y3) >= -Plugin.Physics.AccelerationDirectionTolerance && num19 * Mathf.Sign(y3) < num9)
                {
                    float p2 = ((y3 > 0f) ? Plugin.Physics.SkaterForwardCurve : Plugin.Physics.SkaterBackwardCurve);
                    float num20 = Mathf.Clamp01(Mathf.Max(0f, num19 * Mathf.Sign(y3)) / num9);
                    float num21 = num10 * (Plugin.Physics.SprintAccelBoostMultiplier - 1f);
                    float num22 = num21 * Mathf.Pow(1f - num20, p2) * Mathf.Abs(y3);
                    flatVel += vector2 * (num22 * Mathf.Sign(y3)) * Time.fixedDeltaTime;
                }
                if (y3 > 0f && Plugin.Physics.SprintOverspeedBoost > 0f)
                {
                    float num23 = Vector3.Dot(flatVel, vector2);
                    if (num23 >= num8 - Plugin.Physics.SprintBandEntryMargin && num23 < num9)
                    {
                        flatVel += vector2 * Mathf.Min(Plugin.Physics.SprintOverspeedBoost * y3 * Time.fixedDeltaTime, num9 - num23);
                    }
                }
                if (flag)
                {
                    BodyState.Stamina(__instance).Value = Mathf.Min(1f, BodyState.Stamina(__instance).Value + Plugin.Physics.SprintStaminaRefundRate * Time.fixedDeltaTime * num);
                }
            }
            if (value && !flag5 && (__state.left || __state.right) && !__state.isCarving && !__state.isVanillaSliding && flag)
            {
                BodyState.Stamina(__instance).Value = Mathf.Min(1f, BodyState.Stamina(__instance).Value + Plugin.Physics.SprintStaminaRefundRate * Time.fixedDeltaTime * num);
            }
            if (rhythm.timeSinceSlide < Plugin.Physics.PostSlideAccelerationLimitTime)
            {
                float num24 = Vector3.Dot(flatVel, vector2);
                float num25 = Vector3.Dot(lhs, vector2);
                if (num24 > Plugin.Physics.PostSlideMinForwardSpeed && num24 > num25)
                {
                    float num26 = num10 * Time.fixedDeltaTime;
                    if (num24 > num25 + num26)
                    {
                        float num27 = num24 - (num25 + num26);
                        flatVel -= vector2 * num27;
                    }
                }
            }
            float magnitude2 = flatVel.magnitude;
            float num28 = (flag2 ? Plugin.Physics.ForwardMaxLateralSpeed : Plugin.Physics.BackwardMaxLateralSpeed);
            float num29 = (flag2 ? Plugin.Physics.ForwardLateralAcceleration : Plugin.Physics.BackwardLateralAcceleration);
            float t = Mathf.Clamp01(rhythm.lateralChargeTime / Mathf.Max(0.01f, Plugin.Physics.LateralChargeSeconds));
            float a = num28 * Mathf.Lerp(1f, Plugin.Physics.LateralChargedSpeedMultiplier, t);
            float num30 = Mathf.Max(a, magnitude2);
            float latSpeed = __state.latSpeed;
            float num31 = 0f;
            if (__state.isVanillaSliding)
            {
                rhythm.prevLeft = __state.left;
                rhythm.prevRight = __state.right;
                latSpeed = Vector3.Dot(flatVel, vector);
                rhythm.lastInjectedVector = Vector3.zero;
            }
            else
            {
                if (rhythm.wasVanillaSliding)
                {
                    rhythm.wasVanillaSliding = false;
                }
                float num32 = 0f;
                if (__state.left)
                {
                    num32 -= 1f;
                }
                if (__state.right)
                {
                    num32 += 1f;
                }
                int num33 = ((num32 < -Plugin.Physics.ActiveInputDeadZone) ? (-1) : ((num32 > Plugin.Physics.ActiveInputDeadZone) ? 1 : 0));
                if (num33 != 0 && num33 == rhythm.lateralHoldDirection)
                {
                    rhythm.lateralChargeTime = Mathf.Min(Plugin.Physics.LateralChargeSeconds, rhythm.lateralChargeTime + Time.fixedDeltaTime);
                }
                else
                {
                    rhythm.lateralChargeTime = 0f;
                }
                rhythm.lateralHoldDirection = num33;
                rhythm.timeSinceLastSwitch += Time.fixedDeltaTime;
                if (Mathf.Abs(num32) > Plugin.Physics.ActiveInputDeadZone)
                {
                    rhythm.residualThrust = num32;
                }
                else
                {
                    rhythm.residualThrust = Mathf.MoveTowards(rhythm.residualThrust, 0f, Time.fixedDeltaTime * Plugin.Physics.ResidualPushDecay);
                    rhythm.isBoostActive = false;
                    rhythm.boostQuality = 0f;
                }
                float residualThrust = rhythm.residualThrust;
                if ((rhythm.prevLeft && __state.right) || (rhythm.prevRight && __state.left))
                {
                    float num34 = Mathf.Abs(rhythm.timeSinceLastSwitch - Plugin.Physics.IdealCrossoverTiming);
                    float num35;
                    if (num34 <= Plugin.Physics.CrossoverPerfectWindow)
                    {
                        num35 = 1f;
                    }
                    else if (num34 >= Plugin.Physics.CrossoverFalloffWindow)
                    {
                        num35 = 0f;
                    }
                    else
                    {
                        float num36 = (num34 - Plugin.Physics.CrossoverPerfectWindow) / Mathf.Max(0.0001f, Plugin.Physics.CrossoverFalloffWindow - Plugin.Physics.CrossoverPerfectWindow);
                        num35 = 1f - num36 * num36 * (3f - 2f * num36);
                    }
                    if (num35 > rhythm.boostQuality)
                    {
                        rhythm.boostQuality = num35;
                    }
                    rhythm.isBoostActive = rhythm.boostQuality > 0f;
                    rhythm.timeSinceLastSwitch = 0f;
                }
                int num37 = ((num32 < 0f) ? (-1) : ((num32 > 0f) ? 1 : 0));
                if (num37 != 0)
                {
                    rhythm.lastDirection = num37;
                }
                if (__state.isCarving)
                {
                    __instance.Movement.TurnMultiplier = turnMultiplier * Plugin.Physics.PowerStanceTurnBoost;
                    float num38 = Mathf.Abs(latSpeed);
                    latSpeed *= Mathf.Exp(-Plugin.Physics.CarveLateralDamping * Time.fixedDeltaTime);
                    num31 += Mathf.Max(0f, num38 - Mathf.Abs(latSpeed)) * Plugin.Physics.LateralToForwardTransfer;
                    if (flag)
                    {
                        BodyState.Stamina(__instance).Value = Mathf.Max(0f, BodyState.Stamina(__instance).Value - Plugin.Physics.PowerStanceStaminaDrain * (1f + __instance.Movement.NormalizedMaximumSpeed) * Time.fixedDeltaTime * num);
                    }
                }
                else if (Mathf.Abs(residualThrust) > Plugin.Physics.ActiveInputDeadZone && BodyState.Stamina(__instance).Value > Plugin.Physics.MinimumMechanicStamina)
                {
                    __instance.Movement.TurnMultiplier = turnMultiplier;
                    float num39 = ((Mathf.Abs(latSpeed) > 0.1f) ? Mathf.Sign(latSpeed) : 0f);
                    if (Mathf.Abs(num32) > Plugin.Physics.ActiveInputDeadZone && flag)
                    {
                        float num40 = Plugin.Physics.BaseStaminaDrain * (1f + Mathf.Abs(num32 - num39) * Plugin.Physics.TransitionTaxMultiplier);
                        float num41 = Mathf.Max(0f, magnitude2 - num2);
                        float f = Mathf.Clamp01(num41 / Plugin.Physics.OverspeedStaminaBand);
                        float num42 = 1f + Mathf.Pow(f, Plugin.Physics.OverspeedStaminaExponent);
                        num40 *= num42;
                        if (rhythm.isBoostActive)
                        {
                            num40 *= Plugin.Physics.CrossoverStaminaMultiplier;
                        }
                        BodyState.Stamina(__instance).Value = Mathf.Max(0f, BodyState.Stamina(__instance).Value - num40 * Time.fixedDeltaTime * num);
                    }
                    float num43 = num29 * Mathf.Pow(1f - Mathf.Clamp01(latSpeed * Mathf.Sign(residualThrust) / num30), Plugin.Physics.AccelerationCurve) * Mathf.Abs(residualThrust);
                    if (rhythm.isBoostActive)
                    {
                        float num44 = Mathf.Lerp(1f, Plugin.Physics.CrossoverBoostMultiplier, rhythm.boostQuality);
                        float num45 = Mathf.Sign(residualThrust) * rigidbody.angularVelocity.y;
                        if (num45 > 0f)
                        {
                            num44 += Mathf.Clamp01(num45 * Plugin.Physics.CrossoverAngularVelocityScale) * rhythm.boostQuality;
                        }
                        num43 *= num44;
                    }
                    bool flag6 = latSpeed * Mathf.Sign(residualThrust) > 0f;
                    if (value && Mathf.Abs(latSpeed) >= num8 - Plugin.Physics.SprintBandEntryMargin && flag6)
                    {
                        num43 = Mathf.Min(num43, Plugin.Physics.SprintLateralBandAccel * Mathf.Abs(residualThrust));
                    }
                    else if (!value && Mathf.Abs(latSpeed) >= num8 && flag6)
                    {
                        num43 = 0f;
                    }
                    if (Mathf.Abs(num32) > Plugin.Physics.ActiveInputDeadZone)
                    {
                        latSpeed = ((!(Mathf.Abs(latSpeed) > num30)) ? Mathf.MoveTowards(latSpeed, Mathf.Sign(residualThrust) * num30, num43 * Time.fixedDeltaTime) : (latSpeed * Mathf.Exp((0f - Plugin.Physics.HighSpeedGlideFriction) * Time.fixedDeltaTime)));
                    }
                    else
                    {
                        latSpeed += Mathf.Sign(residualThrust) * num43 * Time.fixedDeltaTime;
                        float num46 = Mathf.Abs(latSpeed);
                        latSpeed *= Mathf.Exp((0f - Mathf.Lerp(Plugin.Physics.LowSpeedGlideFriction, Plugin.Physics.HighSpeedGlideFriction, Mathf.Clamp01(Mathf.Abs(latSpeed) / num30))) * Time.fixedDeltaTime);
                        num31 += Mathf.Max(0f, num46 - Mathf.Abs(latSpeed)) * Plugin.Physics.LateralToForwardTransfer;
                        latSpeed = Mathf.Clamp(latSpeed, 0f - num30, num30);
                    }
                }
                else
                {
                    __instance.Movement.TurnMultiplier = turnMultiplier;
                    float num47 = Mathf.Abs(latSpeed);
                    latSpeed *= Mathf.Exp((0f - Mathf.Lerp(Plugin.Physics.LowSpeedGlideFriction, Plugin.Physics.HighSpeedGlideFriction, Mathf.Clamp01(Mathf.Abs(latSpeed) / num30))) * Time.fixedDeltaTime);
                    num31 += Mathf.Max(0f, num47 - Mathf.Abs(latSpeed)) * Plugin.Physics.LateralToForwardTransfer;
                }
                if (!value && !__state.isCarving && Mathf.Abs(latSpeed) > num8)
                {
                    latSpeed = Mathf.MoveTowards(latSpeed, Mathf.Sign(latSpeed) * num8, Plugin.Physics.SprintLateralCoastBleed * Time.fixedDeltaTime);
                }
                flatVel -= vector * Vector3.Dot(flatVel, vector);
                flatVel += vector * latSpeed;
                if (num31 > 0f)
                {
                    Vector3 vector3 = quaternion * Vector3.forward;
                    float f2 = Vector3.Dot(flatVel, vector3);
                    if (Mathf.Abs(f2) > Plugin.Physics.MomentumTransferMinForwardSpeed)
                    {
                        flatVel += vector3 * num31 * Mathf.Sign(f2);
                    }
                }
                rhythm.lastInjectedVector = vector * latSpeed;
            }
            float magnitude3 = flatVel.magnitude;
            rhythm.recentPeakSpeed = Mathf.Max(magnitude2, Mathf.MoveTowards(rhythm.recentPeakSpeed, num8, Plugin.Physics.SprintCoastBleedRate * Time.fixedDeltaTime));
            float num48 = num8;
            if (value && (__state.left || __state.right))
            {
                num48 = Mathf.Max(num8, num9 - Mathf.Max(0f, Plugin.Physics.SprintLateralBelowForward));
            }
            float num49 = Mathf.Max(num48, rhythm.recentPeakSpeed);
            if (magnitude3 > num49 && magnitude3 > 0.1f)
            {
                flatVel = flatVel / magnitude3 * num49;
            }
            if (num48 > num8)
            {
                rhythm.recentPeakSpeed = Mathf.Max(rhythm.recentPeakSpeed, Mathf.Min(flatVel.magnitude, num48));
            }
            if (value && flatVel.magnitude > num9 && !flag3)
            {
                float num50 = Mathf.MoveTowards(flatVel.magnitude, num9, Plugin.Physics.SprintCoastBleedRate * Time.fixedDeltaTime);
                flatVel = flatVel.normalized * num50;
            }
            if (!value && flatVel.magnitude > num8 && !flag3)
            {
                float num51 = Mathf.MoveTowards(flatVel.magnitude, num8, Plugin.Physics.SprintCoastBleedRate * Time.fixedDeltaTime);
                flatVel = flatVel.normalized * num51;
            }
            float fatigueSpeedLimit = UpdateSprintFatigue(ref rhythm, value, true, flatVel.magnitude);
            float groundSpeedLimit = value ? fatigueSpeedLimit : Plugin.Physics.GlobalMaxGroundSpeed;
            if (flatVel.magnitude > groundSpeedLimit)
            {
                flatVel = flatVel.normalized * groundSpeedLimit;
            }
            float num52 = ((__state.rawMove.y < -Plugin.Physics.MoveInputDeadZone) ? (value ? (num3 * Plugin.Physics.BackwardTopFraction) : (num2 * Plugin.Physics.BackwardTopFractionNormal)) : ((!(Mathf.Abs(__state.rawMove.y) <= Plugin.Physics.MoveInputDeadZone) || (!__state.left && !__state.right)) ? (value ? num9 : num8) : num48));
            Separation.FirstMover(__instance, ref flatVel, __state.rawMove, __state.left, __state.right, value, vector2, vector, num52, num52);
            if (!__state.isCarving && !__state.isVanillaSliding)
            {
                Separation.Escape(__instance, ref flatVel, __state.rawMove, __state.left, __state.right, vector2, vector, num52, flag, num);
            }
            if (!flag3 && Plugin.Physics.BackwardTopFraction > 0f)
            {
                float num53 = 0f - Vector3.Dot(flatVel, vector2);
                float num54 = (value ? (num3 * Plugin.Physics.BackwardTopFraction) : (num2 * Plugin.Physics.BackwardTopFractionNormal));
                if (__state.rawMove.y < -Plugin.Physics.MoveInputDeadZone && !__state.isCarving && !__state.isVanillaSliding && num53 > -Plugin.Physics.AccelerationDirectionTolerance && num53 < num54 && Plugin.Physics.BackwardAccelBoost > 0f)
                {
                    float num55 = Mathf.Clamp01((num53 - Plugin.Physics.BackwardAccelerationRampStartFraction * num54) / Mathf.Max(0.01f, Plugin.Physics.BackwardAccelerationRampWidthFraction * num54));
                    float num56 = Mathf.Min(Plugin.Physics.BackwardAccelBoost * num55 * Mathf.Abs(__state.rawMove.y) * Time.fixedDeltaTime, num54 - Mathf.Max(0f, num53));
                    flatVel -= vector2 * num56;
                    num53 += num56;
                }
                if (num53 > num54)
                {
                    float num57 = 0f;
                    if (__state.rawMove.y < -Plugin.Physics.BackwardCoastInputThreshold && !__state.isCarving && !__state.isVanillaSliding)
                    {
                        float magnitude4 = flatVel.magnitude;
                        num57 = ((!value) ? ((magnitude4 < num4) ? num7 : 0f) : ((!(magnitude4 < num5)) ? 0f : ((magnitude4 < num2) ? GetF(F_BackwardsSprintAcceleration, __instance.Movement, 2f) : GetF(F_BackwardsSprintOverspeedAcceleration, __instance.Movement, 1f))));
                    }
                    float num58 = Mathf.MoveTowards(num53, num54, (Plugin.Physics.BackwardOverCapBleed + num57) * Time.fixedDeltaTime);
                    flatVel += vector2 * (num53 - num58);
                }
            }
            if (value && Plugin.Physics.SprintFatigueMinSpeedFraction < 1f && flatVel.magnitude > groundSpeedLimit)
                flatVel = flatVel.normalized * groundSpeedLimit;
            rigidbody.linearVelocity = new Vector3(flatVel.x, linearVelocity.y, flatVel.z);
            __state.latSpeed = 0f;
            BodyState.Speed(__instance).Value = flatVel.magnitude;
            rhythm.lastFrameVelocity = rigidbody.linearVelocity;
        }
        else
        {
            ReturnStrippedLateral(__instance, ref __state);
            __instance.Movement.TurnMultiplier = turnMultiplier;
            rhythm.lastInjectedVector = Vector3.zero;
            Vector3 linearVelocity2 = rigidbody.linearVelocity;
            Vector3 vector4 = new Vector3(linearVelocity2.x, 0f, linearVelocity2.z);
            float magnitude5 = vector4.magnitude;
            UpdateSprintFatigue(ref rhythm, false, false, magnitude5);
            if (magnitude5 > Plugin.Physics.GlobalMaxAirSpeed && magnitude5 > 0.1f)
            {
                float num59 = Mathf.MoveTowards(magnitude5, Plugin.Physics.GlobalMaxAirSpeed, Plugin.Physics.AirOverspeedBleedRate * Time.fixedDeltaTime);
                vector4 = vector4 / magnitude5 * num59;
                rigidbody.linearVelocity = new Vector3(vector4.x, linearVelocity2.y, vector4.z);
            }
            rhythm.lastFrameVelocity = rigidbody.linearVelocity;
        }
        if (flag)
        {
            rhythm.staminaTick = 0;
        }
        rhythm.prevLeft = __state.left;
        rhythm.prevRight = __state.right;
        RhythmStates[networkObjectId] = rhythm;
    }
}
