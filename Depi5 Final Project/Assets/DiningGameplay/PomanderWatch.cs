using UnityEngine;
using UnityEngine.InputSystem;

namespace HoursBetween
{
    [RequireComponent(typeof(DiningPickup))]
    public sealed class PomanderWatch : MonoBehaviour
    {
        public AnimationClip opening;
        public OVRInput.RawButton buttons = OVRInput.RawButton.A | OVRInput.RawButton.X;
        [Min(.1f)] public float playbackSpeed = 1;
        void Awake() => ResetPose();

        void OnCollisionEnter(Collision contact)
        {
            if (contact.relativeVelocity.magnitude > .65f && TryGetComponent<DiningTarget>(out var target))
                target.Play(target.putBackSound);
        }

        public bool Pressed(DiningPlayer player)
        {
            var keyboard = Keyboard.current;
#if UNITY_EDITOR || UNITY_STANDALONE
            if (keyboard != null && keyboard.xKey.wasPressedThisFrame) return true;
#endif
            return player.IsVR
                ? OVRInput.GetDown(buttons, OVRInput.Controller.Touch)
                : keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
        }

        // Sample only the animated children. Meta controls the watch root.
        public void Pose(float seconds) => opening.SampleAnimation(gameObject, seconds);
        public void ResetPose() => Pose(0);
    }
}
