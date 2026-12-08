using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OPLSkating;

// OPL defaults use the requested league preset; unspecified values retain Workshop v1041 tuning.
public sealed class PhysicsSettings
{
    public float ExplosiveStartMultiplier = 2.5f;
    public float DirectionalBrakeMultiplier = 1f;
    public float SprintAccelBoostMultiplier = 2.2f;
    public float SprintStaminaRefundRate = 0.15f;
    public float SprintOverspeedBoost = 0.4f;
    public float SprintLateralBelowForward = 0.75f;
    public float SprintLateralBandAccel = 1.75f;
    public float SprintLateralCoastBleed = 1f;
    public float BackwardTopFraction = 0.95f;
    public float BackwardTopFractionNormal = 1f;
    public float BackwardOverCapBleed = 0.6f;
    public float BackwardAccelBoost = 1f;
    public float SkaterForwardCurve = 3.19999981f;
    public float SkaterBackwardCurve = 3.3f;
    public float EdgeworkScrubDeadZone = 2f;
    public float EdgeworkFullScrubAngle = 8f;
    public float EdgeworkMinSpeedRetention = 0.85f;
    public float ForwardMaxLateralSpeed = 8f;
    public float BackwardMaxLateralSpeed = 10.5f;
    public float ForwardLateralAcceleration = 30f;
    public float BackwardLateralAcceleration = 20f;
    public float AccelerationCurve = 2f;
    public float LateralChargedSpeedMultiplier = 1f;
    public float LateralChargeSeconds = 1.5999999f;
    public float SprintCoastBleedRate = 0.099999994f;
    public float AirOverspeedBleedRate = 0.1f;
    public float HighSpeedGlideFriction = 0.099999994f;
    public float LowSpeedGlideFriction = 1.1f;
    public float PowerStanceTurnBoost = 1.4f;
    public float BaseStaminaDrain = 0.37f;
    public float TransitionTaxMultiplier = 2.1f;
    public float PowerStanceStaminaDrain = 0.299999982f;
    public float CrossoverBoostMultiplier = 0f;
    public float IdealCrossoverTiming = 0.299999982f;
    public float CrossoverPerfectWindow = 0f;
    public float CrossoverFalloffWindow = 0f;
    public float ResidualPushDecay = 1.5f;
    public float LateralToForwardTransfer = 0f;
    public float MaxVelocitySpikePerFrame = 1.5f;
    public float TackleSpeedThreshold = 8.5f;
    public float TackleForceThreshold = 12f;
    public float TackleBounceMax = 5f;
    public float TackleForceMultiplier = 0.07f;
    public float GlobalMaxGroundSpeed = 14.5f;
    public float GlobalMaxAirSpeed = 10.5f;
    public float BodyHitNoRestoreTime = 0.3f;
    public bool SoftenBodyHits = true;
    public float RammedInverseMass = 0.4f;
    public float RamSpeedMargin = 2.5f;
    public float RamSpeedFull = 5f;
    public bool RearBumpTransfer = true;
    public float RearBumpElasticity = 0.75f;
    public float RearBumpDot = 0.5f;
    public float RearBumpMinSpeed = 2f;
    public float RearBumpMaxGain = 2f;
    public float FallenHitInverseMass = 0.12f;
    public float DiveTripSpeed = 2.5f;
    public bool FirstMoverBurst = true;
    public float FirstMoveRange = 3.5f;
    public float ReactionWindow = 0.3f;
    public float FirstMoveAccel = 2f;
    public float FirstMoveTime = 0.35f;
    public float FirstMoveCooldown = 1.2f;
    public float FirstMoveStamina = 0.02f;
    public float FirstMoveAwayDot = 0.2f;
    public bool PressureEscape = true;
    public float EscapeRange = 4.5f;
    public float EscapeMinClosing = 2.5f;
    public float EscapeFullClosing = 5.5f;
    public float EscapeAccel = 2f;
    public float EscapeAwayDot = 0.2f;
    public float EscapeStaminaPerSecond = 0.04f;

    // Sprint slowdown is disabled when the minimum speed fraction is 1.
    public float SprintFatigueThreshold = 1f;
    public float SprintFatigueBuildSeconds = 20f;
    public float SprintFatigueRecoverySeconds = 0.1f;
    public float SprintFatigueMinSpeedFraction = 1f;

    // Gameplay coefficients that were inline constants in the original mod.
    public float MinimumMechanicStamina = 0.05f;
    public int StaminaUpdateTicks = 3;
    public float CarveLateralDamping = 250f;
    public float PostSlideStartDelay = 0.6f;
    public float PostSlideAccelerationLimitTime = 0.4f;
    public float OverspeedStaminaBand = 3f;
    public float OverspeedStaminaExponent = 2f;
    public float CrossoverStaminaMultiplier = 0.5f;
    public float CrossoverAngularVelocityScale = 0.15f;
    public float RearBumpCooldown = 0.25f;
    public float RearBumpRelativeSpeedThreshold = 0.3f;
    public float RearBumpImpulseFraction = 0.5f;
    public float RearBumpSpikeGraceTime = 0.1f;
    public float ContactGraceTicks = 2f;
    public float VelocityRestoreTolerance = 0.05f;
    public float VelocityRestoreMinSpeed = 1.5f;
    public float VelocityRestoreAlignment = 0.85f;
    public float SprintBandEntryMargin = 0.25f;
    public float MomentumTransferMinForwardSpeed = 0.5f;
    public float BackwardAccelerationRampStartFraction = 0.25f;
    public float BackwardAccelerationRampWidthFraction = 0.25f;
    public float MoveInputDeadZone = 0.1f;
    public float ActiveInputDeadZone = 0.01f;
    public float BackwardCoastInputThreshold = 0.05f;
    public float ForwardDirectionTolerance = 0.1f;
    public float BrakingDirectionThreshold = 0.2f;
    public float AccelerationDirectionTolerance = 0.5f;
    public float PostSlideMinForwardSpeed = 0.2f;
}

public sealed class SkatingConfig
{
    public const string FileName = "OPLSkating.json";
    public int SchemaVersion = 1;
    public PhysicsSettings Physics = new PhysicsSettings();

    // null preserves the value in Puck's current player prefab.
    public Dictionary<string, float?> MovementOverrides = new Dictionary<string, float?>
    {
        ["forwardsAcceleration"] = null,
        ["forwardsSprintAcceleration"] = null,
        ["forwardsSprintOverspeedAcceleration"] = null,
        ["backwardsAcceleration"] = null,
        ["backwardsSprintAcceleration"] = null,
        ["backwardsSprintOverspeedAcceleration"] = null,
        ["brakeAcceleration"] = null,
        ["drag"] = null,
        ["overspeedDrag"] = null,
        ["maxForwardsSpeed"] = null,
        ["maxForwardsSprintSpeed"] = null,
        ["maxBackwardsSpeed"] = null,
        ["maxBackwardsSprintSpeed"] = null,
        ["turnAcceleration"] = null,
        ["turnBrakeAcceleration"] = null,
        ["turnMaxSpeed"] = null,
        ["turnDrag"] = null,
        ["turnOverspeedDrag"] = null,
    };

    // Tackle values are configured in Physics above.
    public Dictionary<string, float?> PlayerBodyOverrides = new Dictionary<string, float?>
    {
        ["gravityMultiplier"] = null,
        ["hoverDistance"] = null,
        ["upwardnessThreshold"] = null,
        ["sidewaysThreshold"] = null,
        ["balanceLossTime"] = null,
        ["balanceRecoveryTime"] = null,
        ["staminaRegenerationRate"] = null,
        ["sprintStaminaDrainRate"] = null,
        ["slideTurnMultiplier"] = null,
        ["slideHoverDistance"] = null,
        ["jumpVelocity"] = null,
        ["jumpStaminaDrain"] = null,
        ["jumpTurnMultiplier"] = null,
        ["twistVelocity"] = null,
        ["twistStaminaDrain"] = null,
        ["dashVelocity"] = null,
        ["dashStaminaDrain"] = null,
        ["dashDrag"] = null,
        ["dashDragTime"] = null,
        ["slideDrag"] = null,
        ["stopDrag"] = null,
        ["fallenDrag"] = null,
        ["stretchSpeed"] = null,
        ["maximumLaterality"] = null,
        ["minimumLaterality"] = null,
        ["minimumLateralitySpeed"] = null,
        ["maximumLateralitySpeed"] = null,
    };

    public static SkatingConfig LoadOrCreate(string path)
    {
        SkatingConfig config = new SkatingConfig();
        if (File.Exists(path))
        {
            JObject document = JObject.Parse(File.ReadAllText(path));
            JProperty settings = document.Property("Settings", StringComparison.OrdinalIgnoreCase);
            if (settings != null)
            {
                if (document.Property("Physics", StringComparison.OrdinalIgnoreCase) != null)
                    throw new InvalidDataException("Supply either Settings or Physics, not both.");
                document["Physics"] = settings.Value;
                settings.Remove();
            }
            config = document.ToObject<SkatingConfig>(JsonSerializer.Create(
                new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error }));
        }
        if (config == null)
        {
            throw new InvalidDataException("The config must contain a JSON object.");
        }

        config.Validate();

        // Add new settings to older configs without replacing existing values.
        string json = config.ToJson();
        if (!File.Exists(path) || File.ReadAllText(path) != json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string pendingPath = path + ".tmp";
            File.WriteAllText(pendingPath, json);
            if (File.Exists(path))
            {
                File.Replace(pendingPath, path, null);
            }
            else
            {
                File.Move(pendingPath, path);
            }
        }
        return config;
    }

    public string ToJson()
    {
        return JsonConvert.SerializeObject(this, Formatting.Indented) + Environment.NewLine;
    }

    public void Validate()
    {
        if (SchemaVersion != 1 || Physics == null || MovementOverrides == null || PlayerBodyOverrides == null)
        {
            throw new InvalidDataException("Expected SchemaVersion 1 and non-null settings sections.");
        }

        string[] signed = { nameof(PhysicsSettings.RearBumpDot), nameof(PhysicsSettings.FirstMoveAwayDot),
            nameof(PhysicsSettings.EscapeAwayDot), nameof(PhysicsSettings.VelocityRestoreAlignment) };
        foreach (FieldInfo field in typeof(PhysicsSettings).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (field.FieldType != typeof(float)) continue;
            float value = (float)field.GetValue(Physics);
            if (float.IsNaN(value) || float.IsInfinity(value) ||
                (signed.Contains(field.Name) ? value < -1f || value > 1f : value < 0f))
            {
                throw new InvalidDataException("Invalid Physics." + field.Name + ": expected a finite " +
                    (signed.Contains(field.Name) ? "value between -1 and 1." : "non-negative value."));
            }
        }

        Require(Physics.StaminaUpdateTicks >= 1 && Physics.StaminaUpdateTicks <= 1000, "StaminaUpdateTicks must be between 1 and 1000.");
        Require(Physics.ForwardMaxLateralSpeed > 0f && Physics.BackwardMaxLateralSpeed > 0f, "Lateral speed caps must be positive.");
        Require(Physics.GlobalMaxGroundSpeed > 0f && Physics.GlobalMaxAirSpeed > 0f, "Global speed caps must be positive.");
        Require(Physics.OverspeedStaminaBand > 0f, "OverspeedStaminaBand must be positive.");
        Require(Physics.EdgeworkFullScrubAngle >= Physics.EdgeworkScrubDeadZone, "EdgeworkFullScrubAngle must be at least EdgeworkScrubDeadZone.");
        Require(Physics.CrossoverFalloffWindow >= Physics.CrossoverPerfectWindow, "CrossoverFalloffWindow must be at least CrossoverPerfectWindow.");
        Require(Physics.RamSpeedFull >= Physics.RamSpeedMargin, "RamSpeedFull must be at least RamSpeedMargin.");
        Require(Physics.EscapeFullClosing >= Physics.EscapeMinClosing, "EscapeFullClosing must be at least EscapeMinClosing.");
        Require(Physics.MinimumMechanicStamina <= 1f, "MinimumMechanicStamina must not exceed 1.");
        Require(Physics.EdgeworkMinSpeedRetention <= 1f && Physics.RearBumpElasticity <= 1f, "Speed retention and rear-bump elasticity must not exceed 1.");
        Require(Physics.RammedInverseMass >= 0.05f && Physics.RammedInverseMass <= 1f, "RammedInverseMass must be between 0.05 and 1.");
        Require(Physics.FallenHitInverseMass >= 0.02f && Physics.FallenHitInverseMass <= 1f, "FallenHitInverseMass must be between 0.02 and 1.");
        Require(Physics.SprintFatigueThreshold > 0f && Physics.SprintFatigueThreshold <= 1f, "SprintFatigueThreshold must be greater than 0 and at most 1.");
        Require(Physics.SprintFatigueBuildSeconds > 0f && Physics.SprintFatigueRecoverySeconds > 0f, "Sprint fatigue build/recovery times must be positive.");
        Require(Physics.SprintFatigueMinSpeedFraction > 0f && Physics.SprintFatigueMinSpeedFraction <= 1f, "SprintFatigueMinSpeedFraction must be greater than 0 and at most 1.");

        var defaults = new SkatingConfig();
        ValidateOverrides(MovementOverrides, defaults.MovementOverrides, "MovementOverrides");
        ValidateOverrides(PlayerBodyOverrides, defaults.PlayerBodyOverrides, "PlayerBodyOverrides");
    }

    private static void ValidateOverrides(Dictionary<string, float?> settings, Dictionary<string, float?> defaults, string section)
    {
        foreach (var pair in settings)
        {
            Require(defaults.ContainsKey(pair.Key), "Unknown " + section + "." + pair.Key);
            if (!pair.Value.HasValue) continue;
            float value = pair.Value.Value;
            Require(!float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f, section + "." + pair.Key + " must be finite and non-negative.");
            if (pair.Key.StartsWith("max", StringComparison.Ordinal) && pair.Key.EndsWith("Speed", StringComparison.Ordinal) ||
                pair.Key == "staminaRegenerationRate" || pair.Key == "sprintStaminaDrainRate")
            {
                Require(value > 0f, section + "." + pair.Key + " must be positive.");
            }
        }
        foreach (var pair in defaults)
        {
            if (!settings.ContainsKey(pair.Key)) settings.Add(pair.Key, null);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
