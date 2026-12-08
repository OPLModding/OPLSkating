using Unity.Netcode;
using UnityEngine;

namespace OPLSkating;

public class BodyContactRecorder : MonoBehaviour
{
    public PlayerBody Body;

    public float LastContactTime = -10f;

    public PlayerBody LastOther;

    private float _lastRearBump = -10f;

    public float LastRearBumpTime => _lastRearBump;

    private static PlayerBody OtherBody(Collision c)
    {
        if (c == null)
        {
            return null;
        }
        if (c.rigidbody != null && c.rigidbody.TryGetComponent<PlayerBody>(out var component))
        {
            return component;
        }
        return (c.gameObject != null) ? c.gameObject.GetComponentInParent<PlayerBody>() : null;
    }

    private void OnCollisionStay(Collision c)
    {
        Touch(c);
    }

    private void OnCollisionEnter(Collision c)
    {
        Touch(c);
        RearBump(c);
    }

    private void RearBump(Collision c)
    {
        if (!Plugin.IsEnabled || !Plugin.Physics.RearBumpTransfer || Body == null || Body.Rigidbody == null || c == null || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || Time.fixedTime - _lastRearBump < Plugin.Physics.RearBumpCooldown)
        {
            return;
        }
        PlayerBody playerBody = OtherBody(c);
        if (playerBody == null || playerBody == Body || playerBody.Rigidbody == null || Body.Player == null || playerBody.Player == null || Body.Player.Role == PlayerRole.Goalie || playerBody.Player.Role == PlayerRole.Goalie || Body.Player.Team == playerBody.Player.Team || Body.HasSlipped || Body.HasFallen || playerBody.HasSlipped || playerBody.HasFallen || !Body.IsGrounded || !playerBody.IsGrounded || !BodyContacts.TryGetSnapshot(Body, out var vel) || !BodyContacts.TryGetSnapshot(playerBody, out var vel2))
        {
            return;
        }
        Vector3 vector = Body.Rigidbody.position - playerBody.Rigidbody.position;
        vector.y = 0f;
        if (vector.sqrMagnitude < 0.0001f)
        {
            return;
        }
        vector.Normalize();
        if (!BodyContacts.IsRearBump(vel, vector))
        {
            return;
        }
        float num = Vector3.Dot(vel2 - vel, vector);
        if (!(num <= Plugin.Physics.RearBumpRelativeSpeedThreshold))
        {
            float num2 = Mathf.Clamp01(Plugin.Physics.RearBumpElasticity);
            float num3 = Mathf.Min(num2 * num * Plugin.Physics.RearBumpImpulseFraction, Mathf.Max(0f, Plugin.Physics.RearBumpMaxGain));
            _lastRearBump = Time.fixedTime;
            Body.Rigidbody.AddForce(vector * num3, ForceMode.VelocityChange);
            if (!playerBody.Rigidbody.isKinematic)
            {
                playerBody.Rigidbody.AddForce(-vector * num3, ForceMode.VelocityChange);
            }
        }
    }

    private void Touch(Collision c)
    {
        if (!Plugin.IsEnabled) return;
        PlayerBody playerBody = OtherBody(c);
        if (!(playerBody == null) && !(playerBody == Body))
        {
            LastContactTime = Time.fixedTime;
            LastOther = playerBody;
        }
    }
}
