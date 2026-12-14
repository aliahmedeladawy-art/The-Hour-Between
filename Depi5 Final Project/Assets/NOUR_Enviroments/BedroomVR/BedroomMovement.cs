using Oculus.Interaction;
using UnityEngine;

namespace Nour.Bedroom
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(OVRCameraRig), typeof(CharacterController))]
    public sealed class BedroomMovement : MonoBehaviour
    {
        [SerializeField, Min(0f)] float walkSpeed = 1.5f;
        BedroomLetter letter;
        OVRCameraRig rig;
        CharacterController body;

        void Awake()
        {
            letter = GetComponent<BedroomLetter>();
            rig = GetComponent<OVRCameraRig>();
            body = GetComponent<CharacterController>();
        }

        void OnEnable()
        {
            rig.UpdatedAnchors += FollowHead;
        }

        void OnDisable()
        {
            rig.UpdatedAnchors -= FollowHead;
        }

        void Start()
        {
            // Do not bump into our own tracked devices or push the key away when reaching down.
            foreach (var other in GetComponentsInChildren<Collider>(true))
                if (other != body && !other.isTrigger) Physics.IgnoreCollision(body, other);

            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.activeInHierarchy) IgnoreHeldObjects(root);
        }

        internal void IgnoreHeldObjects(GameObject root)
        {
            foreach (var item in root.GetComponentsInChildren<Grabbable>(true))
                    if (!item.GetComponent<BedroomJoint>())
                        foreach (var other in item.GetComponentsInChildren<Collider>(true))
                            Physics.IgnoreCollision(body, other);
        }

        void FollowHead(OVRCameraRig cameraRig)
        {
            if (!body.enabled || !cameraRig.centerEyeAnchor || !cameraRig.trackingSpace) return;
            // Simulator WASD changes the tracked pose, bypassing CharacterController.Move.
            // Consume its planar delta once, including on the before-render tracking update.
            Vector3 delta = cameraRig.centerEyeAnchor.position - transform.position;
            delta.y = 0;
            if (delta.sqrMagnitude < 0.00000001f) return;
            cameraRig.trackingSpace.position -= delta;
            Move(delta);
        }

        void Update()
        {
            if ((letter && letter.Busy)) return;
            if (!body.enabled || !rig.centerEyeAnchor || walkSpeed <= 0f) return;
            Vector2 stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);
            if (stick.sqrMagnitude < .01f) return;
            var forward = Vector3.ProjectOnPlane(rig.centerEyeAnchor.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            Move((forward * stick.y + right * stick.x) * (walkSpeed * Time.deltaTime));
        }

        public bool CanArrive(Vector3 offset)
        {
            Physics.SyncTransforms();
            var center = transform.TransformPoint(body.center) + offset;
            var half = Vector3.up * (body.height * .5f - body.radius);
            foreach (var obstacle in Physics.OverlapCapsule(center - half, center + half,
                         body.radius - body.skinWidth, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                if (obstacle.transform.IsChildOf(transform)) continue;
                if (obstacle.attachedRigidbody && obstacle.attachedRigidbody.GetComponent<Grabbable>() &&
                    !obstacle.attachedRigidbody.GetComponent<BedroomJoint>()) continue;
                return false;
            }
            return true;
        }

        void Move(Vector3 delta)
        {
            // The two rooms are level. Keep the floor reference fixed on angled furniture.
            float floor = transform.position.y;
            body.Move(delta);
            var pos = transform.position;
            if (Mathf.Abs(pos.y - floor) > .0001f)
            {
                pos.y = floor;
                transform.position = pos;
                Physics.SyncTransforms();
            }
        }
    }
}