using System.Collections.Generic;
using UnityEngine;

namespace OPLSkating;

public static class Separation
{
    private sealed class Mover
    {
        public float LastInit = -10f;

        public float BurstUntil = -1f;

        public float CooldownUntil = -1f;

        public int PrevMove;

        public int PrevLat;

        public bool PrevSprint;
    }

    private static readonly Dictionary<EntityId, Mover> Movers = new Dictionary<EntityId, Mover>();

    private static readonly List<PlayerBody> Bodies = new List<PlayerBody>();

    private static float _bodiesAt = -1f;

    public static void Clear()
    {
        Movers.Clear();
        Bodies.Clear();
        _bodiesAt = -1f;
    }

    public static void Forget(PlayerBody b)
    {
        if (b != null)
        {
            Movers.Remove(b.GetEntityId());
        }
    }

    private static Mover Get(PlayerBody b)
    {
        EntityId instanceID = b.GetEntityId();
        if (!Movers.TryGetValue(instanceID, out var value))
        {
            value = new Mover();
            Movers[instanceID] = value;
        }
        return value;
    }

    private static void RefreshBodies()
    {
        if (Time.fixedTime == _bodiesAt)
        {
            return;
        }
        _bodiesAt = Time.fixedTime;
        Bodies.Clear();
        PlayerBody[] array = Object.FindObjectsByType<PlayerBody>();
        foreach (PlayerBody playerBody in array)
        {
            if (playerBody != null && playerBody.Player != null && playerBody.Player.Role != PlayerRole.Goalie && playerBody.Rigidbody != null)
            {
                Bodies.Add(playerBody);
            }
        }
    }

    private static PlayerBody NearestOpponent(PlayerBody me, float range)
    {
        RefreshBodies();
        PlayerBody result = null;
        float num = range * range;
        Vector3 position = me.Rigidbody.position;
        for (int i = 0; i < Bodies.Count; i++)
        {
            PlayerBody playerBody = Bodies[i];
            if (!(playerBody == me) && !(playerBody == null) && !(playerBody.Player == null) && playerBody.Player.Team != me.Player.Team)
            {
                float sqrMagnitude = (playerBody.Rigidbody.position - position).sqrMagnitude;
                if (sqrMagnitude < num)
                {
                    num = sqrMagnitude;
                    result = playerBody;
                }
            }
        }
        return result;
    }

    public static void FirstMover(PlayerBody me, ref Vector3 flatVel, Vector2 move, bool left, bool right, bool sprinting, Vector3 fwd, Vector3 rightV, float baseCap, float sprintCap)
    {
        if (!Plugin.Physics.FirstMoverBurst)
        {
            return;
        }
        Mover mover = Get(me);
        float fixedTime = Time.fixedTime;
        int num = ((move.y > Plugin.Physics.MoveInputDeadZone) ? 1 : ((move.y < -Plugin.Physics.MoveInputDeadZone) ? (-1) : 0));
        int num2 = ((left != right) ? (right ? 1 : (-1)) : 0);
        bool flag = (num != 0 && num != mover.PrevMove) || (num2 != 0 && num2 != mover.PrevLat) || (sprinting && !mover.PrevSprint);
        mover.PrevMove = num;
        mover.PrevLat = num2;
        mover.PrevSprint = sprinting;
        if (flag)
        {
            if (fixedTime - mover.LastInit >= Plugin.Physics.FirstMoveCooldown)
            {
                mover.LastInit = fixedTime;
            }
            if (fixedTime >= mover.CooldownUntil && (num != 0 || num2 != 0))
            {
                PlayerBody playerBody = NearestOpponent(me, Plugin.Physics.FirstMoveRange);
                Vector3 vector = fwd * num + rightV * num2;
                Vector3 vector2 = ((playerBody != null) ? (playerBody.Rigidbody.position - me.Rigidbody.position) : Vector3.zero);
                vector2.y = 0f;
                bool flag2 = playerBody != null && vector.sqrMagnitude > 0.0001f && vector2.sqrMagnitude > 0.0001f && Vector3.Dot(vector.normalized, vector2.normalized) <= Plugin.Physics.FirstMoveAwayDot;
                if (playerBody != null && flag2)
                {
                    Mover mover2 = Get(playerBody);
                    if (fixedTime - mover2.LastInit > Plugin.Physics.ReactionWindow)
                    {
                        mover.BurstUntil = fixedTime + Plugin.Physics.FirstMoveTime;
                        mover.CooldownUntil = fixedTime + Plugin.Physics.FirstMoveCooldown;
                        BodyState.Stamina(me).Value = Mathf.Max(0f, BodyState.Stamina(me).Value - Plugin.Physics.FirstMoveStamina);
                    }
                }
            }
        }
        if (fixedTime >= mover.BurstUntil || (num == 0 && num2 == 0))
        {
            return;
        }
        Vector3 vector3 = fwd * num + rightV * num2;
        if (!(vector3.sqrMagnitude < 0.0001f))
        {
            vector3.Normalize();
            float num3 = (sprinting ? sprintCap : baseCap);
            float num4 = Vector3.Dot(flatVel, vector3);
            if (!(num4 >= num3))
            {
                flatVel += vector3 * Mathf.Min(Plugin.Physics.FirstMoveAccel * Time.fixedDeltaTime, num3 - Mathf.Max(0f, num4));
            }
        }
    }

    public static void Escape(PlayerBody me, ref Vector3 flatVel, Vector2 move, bool left, bool right, Vector3 fwd, Vector3 rightV, float cap, bool applyStamina, float staminaMult)
    {
        if (!Plugin.Physics.PressureEscape || me == null || me.Player == null || me.Player.Role == PlayerRole.Goalie || BodyState.Stamina(me).Value <= Plugin.Physics.MinimumMechanicStamina)
        {
            return;
        }
        int num = ((move.y > Plugin.Physics.MoveInputDeadZone) ? 1 : ((move.y < -Plugin.Physics.MoveInputDeadZone) ? (-1) : 0));
        int num2 = ((left != right) ? (right ? 1 : (-1)) : 0);
        if (num == 0 && num2 == 0)
        {
            return;
        }
        Vector3 vector = fwd * num + rightV * num2;
        vector.y = 0f;
        if (vector.sqrMagnitude < 0.0001f)
        {
            return;
        }
        vector.Normalize();
        PlayerBody playerBody = NearestOpponent(me, Plugin.Physics.EscapeRange);
        if (playerBody == null || playerBody.Rigidbody == null || playerBody.HasFallen)
        {
            return;
        }
        Vector3 vector2 = playerBody.Rigidbody.position - me.Rigidbody.position;
        vector2.y = 0f;
        if (vector2.sqrMagnitude < 0.0001f)
        {
            return;
        }
        vector2.Normalize();
        if (Vector3.Dot(vector, vector2) > Plugin.Physics.EscapeAwayDot)
        {
            return;
        }
        Vector3 linearVelocity = playerBody.Rigidbody.linearVelocity;
        Vector3 linearVelocity2 = me.Rigidbody.linearVelocity;
        linearVelocity.y = 0f;
        linearVelocity2.y = 0f;
        float num3 = Vector3.Dot(linearVelocity - linearVelocity2, -vector2);
        float num4 = Mathf.Clamp01((num3 - Plugin.Physics.EscapeMinClosing) / Mathf.Max(0.01f, Plugin.Physics.EscapeFullClosing - Plugin.Physics.EscapeMinClosing));
        if (num4 <= 0f)
        {
            return;
        }
        float num5 = Vector3.Dot(flatVel, vector);
        if (!(num5 >= cap))
        {
            flatVel += vector * Mathf.Min(Plugin.Physics.EscapeAccel * num4 * Time.fixedDeltaTime, cap - Mathf.Max(0f, num5));
            if (applyStamina)
            {
                BodyState.Stamina(me).Value = Mathf.Max(0f, BodyState.Stamina(me).Value - Plugin.Physics.EscapeStaminaPerSecond * num4 * Time.fixedDeltaTime * staminaMult);
            }
        }
    }
}
