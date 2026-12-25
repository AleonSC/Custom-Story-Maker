using UnityEngine;

namespace StoryMaker
{
    /// <summary>The player's flashlight. It shines where they look.</summary>
    public sealed class Torch
    {
        public bool owned, on;
        readonly PlaySession session;
        readonly Light lamp;
        Quaternion aim; bool shining;

        /// <summary>They have a light and keep it off, so they are harder to notice.</summary>
        public bool Dark => owned && !on;

        public Torch(PlaySession session)
        {
            this.session = session;
            var go = new GameObject("Flashlight");
            go.transform.SetParent(session.player.go.transform, false);
            lamp = go.AddComponent<Light>();
            lamp.type = LightType.Spot; lamp.color = new Color(1f, 0.94f, 0.82f); lamp.intensity = 9f; lamp.range = 20f;
            lamp.spotAngle = 54f; lamp.innerSpotAngle = 20f; lamp.shadows = LightShadows.Soft; lamp.enabled = false;
        }

        public void Switch()
        {
            if (!owned) return;
            on = !on;
            AudioBank.Play("Click", 0.5f, on ? 1f : 0.85f);
        }

        public void Tick(float dt)
        {
            bool shine = owned && on && !session.driving.On;
            lamp.enabled = shine;
            if (!shine) { shining = false; return; }
            var player = session.player; var body = player.go.transform; var camera = session.camera;
            // On a placed shot nobody is looking around, so it points where the body does.
            var want = camera.OnPlayer ? Quaternion.Euler(player.firstPerson ? camera.pitch : Mathf.Clamp(camera.pitch - 8f, -30f, 30f), camera.yaw, 0) : Quaternion.Euler(6f, body.eulerAngles.y, 0);
            aim = shining ? Quaternion.Slerp(aim, want, 1f - Mathf.Exp(-16f * dt)) : want; shining = true;
            // Held out in front, or the player would stand in their own light.
            var from = camera.OnPlayer && player.firstPerson && !camera.Blending ? camera.Position + aim * new Vector3(0.14f, -0.12f, 0.2f) : body.position + new Vector3(0, player.person.view.Height * 0.72f, 0) + aim * new Vector3(0.12f, 0, 0.42f);
            lamp.transform.SetPositionAndRotation(from, aim);
        }
    }
}
