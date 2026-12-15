using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR;

namespace Elnemr
{
    /// <summary>
    /// Persistent player. XRI handles controller tracking, grabbing, gravity and locomotion.
    /// In desktop mode, drive the very same CharacterController and camera.
    /// </summary>
    [DefaultExecutionOrder(-230), DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class HourRig : MonoBehaviour
    {
        public Camera head;
        public CharacterController body;
        public InputActionReference travel;
        public Image comfortFade;
        [Range(.5f, 3f)] public float walkSpeed = 1.5f;
        [Range(.03f, .4f)] public float degreesPerPixel = .14f;
        [Range(1.2f, 2f)] public float desktopEyeHeight = 1.63f;

        readonly Collider[] overlaps = new Collider[32];
        TrackedPoseDriver driver;
        float pitch;
        bool desktop, keyboardOverride;
        public bool DesktopMode => desktop;
        bool travelPending;
        Unity.XR.CoreUtils.XROrigin origin;

        // OpenXR can submit its button events in BeforeRender. Consume each edge once on Update.
        void OnEnable()
        {
            if(travel) travel.action.performed+=RememberTravel;
            Application.onBeforeRender+=ConstrainTrackedStep;
        }
        void OnDisable()
        {
            if(travel) travel.action.performed-=RememberTravel;
            Application.onBeforeRender-=ConstrainTrackedStep;
            travelPending=false;
        }
        void RememberTravel(InputAction.CallbackContext context)=>travelPending=true;
        public bool TravelPressed
        {
            get
            {
                bool pressed=travelPending;
                travelPending=false;
                return pressed || (Keyboard.current!=null && Keyboard.current.pKey.wasPressedThisFrame);
            }
        }

        public void Pulse(float strength)
        {
            float amplitude = Mathf.Clamp01(strength);
            Impulse(XRNode.LeftHand, amplitude);
            Impulse(XRNode.RightHand, amplitude);
        }

        static void Impulse(XRNode node, float amplitude)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.isValid && device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                device.SendHapticImpulse(0, amplitude, .075f);
        }

        void Awake()
        {
            if (comfortFade) comfortFade.enabled = false;
            origin=GetComponent<Unity.XR.CoreUtils.XROrigin>();
            driver = head.GetComponent<TrackedPoseDriver>();
            SetTrackingMode();
        }

        void SetTrackingMode()
        {
            bool noHeadset = keyboardOverride || !XRSettings.isDeviceActive && InputSystem.GetDevice<XRHMD>() == null;
            if (noHeadset == desktop) return;
            desktop = noHeadset;
            if (driver) driver.enabled = !desktop;
            if (!desktop)
            {
                bool floor = origin && (origin.CurrentTrackingOriginMode & TrackingOriginModeFlags.Floor)!=0;
                head.transform.parent.localPosition=floor?Vector3.zero:Vector3.up*desktopEyeHeight;
                return;
            }
            // Switching to keyboard keeps the player at the last tracked floor position.
            var center = body.center;
            transform.position += transform.TransformVector(new Vector3(center.x, 0, center.z));
            body.center = Vector3.up * center.y;
            pitch = 0;
            head.transform.localRotation = Quaternion.identity;
            head.transform.localPosition = Vector3.zero;
            head.transform.parent.localPosition = Vector3.up * desktopEyeHeight;
        }

        void Update()
        {
#if UNITY_EDITOR
            if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
            {
                keyboardOverride = !keyboardOverride;
                foreach(Transform child in head.transform.parent)
                    if(child.name=="Left Controller"||child.name=="Right Controller")
                        child.gameObject.SetActive(!keyboardOverride);
            }
#endif
            SetTrackingMode();
            if (!desktop)
            {
                if(origin && (origin.CurrentTrackingOriginMode & TrackingOriginModeFlags.Floor)!=0 &&
                   Mathf.Abs(head.transform.parent.localPosition.y)>.001f)
                    head.transform.parent.localPosition=Vector3.zero;
                ConstrainTrackedStep();
                return;
            }
            head.transform.parent.localPosition=Vector3.up*desktopEyeHeight;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                var delta = mouse.delta.ReadValue() * degreesPerPixel;
                pitch = Mathf.Clamp(pitch - delta.y, -85, 85);
                transform.Rotate(Vector3.up, delta.x, Space.World);
                head.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }

            if (keys == null || !body.enabled) return;
            var move = new Vector3(keys.dKey.ReadValue()-keys.aKey.ReadValue(), 0,
                                   keys.wKey.ReadValue()-keys.sKey.ReadValue());
            // GravityProvider keeps the controller centred on the head and on the floor.
            if (move.sqrMagnitude > 0)
                body.Move(transform.TransformDirection(move.normalized) * (walkSpeed * Time.deltaTime));
        }

        bool Solid(Collider col)
        {
            if (!col || col == body || col.transform.IsChildOf(transform)) return false;
            if (col.TryGetComponent<HourItem>(out var item) && item.kind == Use.Lamp) return false;
            // Mounted pickups and carried objects must not prevent a timeline change.
            var rb = col.attachedRigidbody;
            return !rb || (rb.isKinematic &&
                !rb.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(out _));
        }

        /// <summary>Run immediately after enabling the destination and before committing travel.</summary>
        public bool CanStand()
        {
            Physics.SyncTransforms();
            Vector3 eye = head.transform.position;
            float radius = Mathf.Max(.08f, body.radius - body.skinWidth);
            Vector3 bottom = new Vector3(eye.x, transform.position.y + radius + .055f, eye.z);
            Vector3 top = new Vector3(eye.x, Mathf.Max(bottom.y, eye.y + .10f - radius), eye.z);
            int n = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; ++i)
                if (Solid(overlaps[i])) return false;
            return n < overlaps.Length;
        }

        // XRI's gravity provider normally snaps the capsule centre to the new HMD position.
        // Sweep that displacement first, including tracking samples received before rendering.
        [BeforeRenderOrder(100)]
        void ConstrainTrackedStep()
        {
            if (desktop || !body || !body.enabled || !head) return;
            var eye = transform.InverseTransformPoint(head.transform.position);
            var center = body.center;
            float height = Mathf.Max(body.radius * 2, eye.y);
            if (Mathf.Abs(body.height - height) > .001f)
            {
                body.height = height;
                center.y = height * .5f + body.skinWidth;
                body.center = center;
            }
            Vector3 step = transform.TransformVector(new Vector3(eye.x-center.x, 0, eye.z-center.z));
            if (step.sqrMagnitude < 1e-10f) return;
            body.Move(step);
            // The headset already supplies the requested movement. Only the blocked
            // portion should move the origin, with the hands following it as a unit.
            transform.position -= step;
            body.center = new Vector3(eye.x, center.y, eye.z);
        }
    }
}
