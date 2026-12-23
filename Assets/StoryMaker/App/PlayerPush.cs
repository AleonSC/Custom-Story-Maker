using UnityEngine;

namespace StoryMaker
{
    /// <summary>Shoves loose objects the player walks into.</summary>
    public sealed class PlayerPush : MonoBehaviour
    {
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var b = hit.rigidbody;
            if (b == null || b.isKinematic || hit.moveDirection.y < -0.3f) return;
            var push = new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z) * Mathf.Min(2.5f, 6f / Mathf.Max(1f, b.mass));
            b.linearVelocity = new Vector3(push.x, b.linearVelocity.y, push.z);
        }
    }
}
