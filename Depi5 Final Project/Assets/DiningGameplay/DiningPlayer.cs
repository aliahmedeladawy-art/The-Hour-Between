using System.Collections;
using Oculus.Interaction.Locomotion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Management;

namespace HoursBetween
{
    public sealed class DiningPlayer : MonoBehaviour
    {
        [Header("Play Mode")]
        [Tooltip("Enable for Quest Link or Meta XR Simulator. Leave off for the laptop mouse.")]
        public bool useVRInEditor;
        public UnityEngine.CharacterController body;
        public Camera desktop;
        public OVRCameraRig rig;
        public FirstPersonLocomotor locomotor;
        [Range(.5f, 3)] public float speed = 1.65f;
        public float reach = 3.3f;
        [Range(-20, 30)] public float laptopLookDown = 11f;
        public string releaseHint = "Release to put back";
        public DiningTarget[] targets;

        public bool IsVR { get; private set; }
        public Transform Eye => IsVR ? rig.centerEyeAnchor : desktop.transform;
        public string Hint { get; private set; }
        DiningPickup held;
        public bool Holding(DiningPickup item) => held == item;
        float yaw, pitch;
        bool startedXR;

        public void Initialize()
        {
            yaw = desktop.transform.eulerAngles.y;
            pitch = laptopLookDown;
            desktop.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            if (Application.isEditor && useVRInEditor)
            {
                desktop.GetComponent<AudioListener>().enabled = false;
                StartCoroutine(StartHeadset());
            }
            else SetMode(!Application.isEditor && XRGeneralSettings.Instance.Manager.activeLoader);
        }

        IEnumerator StartHeadset()
        {
            var manager = XRGeneralSettings.Instance.Manager;
            if (!manager.activeLoader) yield return manager.InitializeLoader();
            if (manager.activeLoader)
            {
                manager.StartSubsystems();
                startedXR = true;
            }
            else Debug.LogWarning("XR unavailable. Using mouse and keyboard.");
            SetMode(manager.activeLoader);
        }

        void SetMode(bool vr)
        {
            IsVR = vr;
            desktop.GetComponent<AudioListener>().enabled = !vr;
            body.gameObject.SetActive(!vr);
            rig.gameObject.SetActive(vr);
            if (vr) StartCoroutine(FaceTable());
        }

        IEnumerator FaceTable()
        {
            yield return new WaitUntil(() => OVRManager.isHmdPresent);
            yield return new WaitForEndOfFrame();
            var facing = Quaternion.Euler(0, yaw, 0);
            locomotor.HandleLocomotionEvent(new LocomotionEvent(GetInstanceID(), facing,
                LocomotionEvent.RotationType.Absolute));
        }

        void OnDestroy()
        {
            if (!startedXR) return;
            var manager = XRGeneralSettings.Instance.Manager;
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }

        public void Tick(bool busy)
        {
            Hint = "";
            if (busy) return;
            if (IsVR) ReadControllers();
            else ReadLaptop();
        }

        void Move(Vector2 input)
        {
            if (input.sqrMagnitude < .025f) return;
            Vector3 forward = Vector3.ProjectOnPlane(Eye.forward, Vector3.up).normalized;
            Vector3 direction = forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
            body.Move(Vector3.ClampMagnitude(direction, 1) * (speed * Time.deltaTime));
        }

        [Range(.5f, 2.5f)] public float walkingSpeed=1.35f;
        [Range(15,90)] public float turnAngle=45;
        public GameObject rightTeleport;
        public GameObject[] replacedInputs;
        bool turned;

        void ReadControllers()
        {
            foreach(var input in replacedInputs)
                if(input && input.activeSelf) input.SetActive(false);
            if(rightTeleport && !rightTeleport.activeSelf) rightTeleport.SetActive(true);
            Vector2 stick=OVRInput.Get(OVRInput.RawAxis2D.LThumbstick, OVRInput.Controller.Touch);
            if(stick.sqrMagnitude>.04f)
            {
                var forward=Vector3.ProjectOnPlane(Eye.forward,Vector3.up).normalized;
                var delta=forward*stick.y+Vector3.Cross(Vector3.up,forward)*stick.x;
                locomotor.HandleLocomotionEvent(new LocomotionEvent(GetInstanceID(),
                    Vector3.ClampMagnitude(delta,1)*walkingSpeed*Time.deltaTime,LocomotionEvent.TranslationType.Relative));
            }
            var turn=OVRInput.Get(OVRInput.RawAxis2D.RThumbstick, OVRInput.Controller.Touch);
            if(!turned && Mathf.Abs(turn.x)>.75f && Mathf.Abs(turn.y)<.45f)
            {
                turned=true;
                locomotor.HandleLocomotionEvent(new LocomotionEvent(GetInstanceID(),
                    Quaternion.Euler(0,Mathf.Sign(turn.x)*turnAngle,0),LocomotionEvent.RotationType.Relative));
            }
            if(turn.magnitude<.4f) turned=false;
            foreach (var target in targets)
            {
                if (!target.isActiveAndEnabled || !target.Hovered) continue;
                Hint = (target.ray ? "Trigger: " : "Grip or pinch: ") + target.prompt;
                break;
            }
        }

        void ReadLaptop()
        {
            var keys = Keyboard.current;
            if (keys != null)
                Move(new Vector2(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                                 keys.wKey.ReadValue() - keys.sKey.ReadValue()));
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue() * .16f;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -78, 78);
                desktop.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            }

            Ray ray = desktop.ScreenPointToRay(mouse.position.ReadValue());
            if (held)
            {
                Hint = held.returnOnRelease ? releaseHint : "Release to drop";
                if (!mouse.leftButton.isPressed) Release();
                else held.transform.position += ray.GetPoint(.72f) - held.GetComponent<Collider>().bounds.center;
                return;
            }

            DiningTarget closest = null;
            float distance = reach;
            foreach (var target in targets)
            {
                if (!target.isActiveAndEnabled || !target.hit.Raycast(ray, out var hit, distance)) continue;
                closest = target;
                distance = hit.distance;
            }
            if (!closest) return;
            var pickup = closest.GetComponent<DiningPickup>();
            bool canCarry = pickup && !closest.ray && (pickup.returnOnRelease || pickup.GetComponent<PomanderWatch>());
            Hint = (canCarry ? "Hold left mouse to grab: " : "Click: ") + closest.prompt;
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (canCarry)
            {
                held = pickup;
                held.body.isKinematic = true;
            }
            closest.Use();
        }

        public void Release()
        {
            if (!held) return;
            if (held.returnOnRelease) held.ReturnHome();
            else held.body.isKinematic = false;
            held = null;
        }
    }
}
