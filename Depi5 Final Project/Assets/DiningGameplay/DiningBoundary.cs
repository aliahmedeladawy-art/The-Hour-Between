using UnityEngine;
using Oculus.Interaction.Locomotion;

namespace HoursBetween
{
    // Run after the Meta controller has swept the tracked movement against the room.
    [DefaultExecutionOrder(200)]
    public sealed class DiningBoundary : MonoBehaviour
    {
        public DiningPlayer player;
        public Oculus.Interaction.Locomotion.CharacterController capsule;
        [Range(.01f, .08f)] public float allowance = .035f;

        void Update()
        {
            if (!player.IsVR || !capsule.isActiveAndEnabled || !OVRManager.isHmdPresent) return;
            // Match the head centre used by FirstPersonLocomotor in Meta XR 210.
            var eye = player.Eye;
            var offset = eye.position - eye.forward * .0965f - capsule.Pose.position;
            offset.y = 0;
            if (offset.sqrMagnitude > allowance * allowance)
                player.locomotor.ResetPlayerToCharacter();
        }
    }
}
