using Oculus.Interaction;
using UnityEngine;

namespace Nour.Bedroom
{
    [DefaultExecutionOrder(100)]
    public sealed class BedroomTimeTravel : MonoBehaviour
    {
        [SerializeField] Grabbable pomander;
        [SerializeField] Transform pastFloor, presentFloor;
        [SerializeField] OVRInput.RawButton buttons = OVRInput.RawButton.A | OVRInput.RawButton.X;
        Vector3 floorOffset, returnPoint;
        [SerializeField] BedroomRay leftRay, rightRay;
        public BedroomPuzzle puzzle;
        public AudioSource clock, snap;
        bool upstairs;
        GameObject pastRoom, presentRoom;
        readonly System.Collections.Generic.List<Grabbable> items = new();
        float nextJump;

        internal Grabbable Pomander => pomander;

#if UNITY_EDITOR_WIN
        // In Hand mode the simulator owns keyboard focus and sends no Touch A/X.
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern System.IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int GetWindowText(System.IntPtr window, System.Text.StringBuilder text, int size);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int key);
        readonly System.Text.StringBuilder title = new System.Text.StringBuilder(128);
        bool wasDown, simulatorFocused;

        bool SimulatorPress()
        {
            bool down = Application.isFocused && UnityEngine.InputSystem.Keyboard.current?.bKey.isPressed == true;
            int count = GetWindowText(GetForegroundWindow(), title, title.Capacity);
            bool simulator = count == "Meta XR Simulator".Length && title.ToString() == "Meta XR Simulator";
            if (simulator)
            {
                // A tap can start and end between two slow XR frames. Discard stale
                // presses on focus changes, and emit only one edge per hold.
                short state = GetAsyncKeyState(0x42);
                down |= state < 0 || (simulatorFocused && (state & 1) != 0);
            }
            simulatorFocused = simulator;
            bool rising = down && !wasDown;
            wasDown = down;
            return rising;
        }
#endif
        void Awake()
        {
            if (!pomander || !pastFloor || !presentFloor)
            {
                Debug.LogError("Missing bedroom time travel reference", this);
                enabled = false;
                return;
            }
            pastRoom = pastFloor.root.gameObject;
            presentRoom = presentFloor.root.gameObject;
            if (pastRoom == presentRoom || pastRoom == gameObject || presentRoom == gameObject)
            {
                Debug.LogError("Time travel needs two independent room roots.", this);
                enabled = false;
                return;
            }
            pastRoom.SetActive(true);
            presentRoom.SetActive(false);
            floorOffset = presentFloor.position - pastFloor.position;
            returnPoint = pomander.transform.position;
            returnPoint.y = pastFloor.position.y + .37f;
        }

        void LateUpdate()
        {
            bool jump = OVRInput.GetDown(buttons);
#if UNITY_EDITOR_WIN
            jump |= SimulatorPress();
#endif
            if (!pomander || pomander.GrabPoints == null) return;
            if (pomander.GrabPoints.Count == 0)
            {
                // Recover the unique key if it falls outside the playable floor.
                var safe = returnPoint + (upstairs ? floorOffset : Vector3.zero);
                if (pomander.transform.position.y < safe.y - 1f)
                {
                    var body = pomander.GetComponent<Rigidbody>();
                    body.position = safe;
                    body.linearVelocity = body.angularVelocity = Vector3.zero;
                }
                return;
            }
            if (jump) TryJump();
        }

        internal bool TryJump()
        {
            if (TryGetComponent<BedroomTeleport>(out var teleport) && teleport.Busy) return false;
            if ((puzzle && puzzle.letter && puzzle.letter.Busy)) return false;
            if (!pomander || pomander.GrabPoints == null || pomander.GrabPoints.Count == 0 || Time.time < nextJump) return false;
            if ((leftRay && leftRay.IsPulling(pomander)) || (rightRay && rightRay.IsPulling(pomander))) return false;
            var offset = upstairs ? -floorOffset : floorOffset;
            var origin = upstairs ? presentRoom : pastRoom;
            var destination = upstairs ? pastRoom : presentRoom;
            origin.GetComponentsInChildren(false, items);
            foreach (var item in items)
            {
                if (item.GrabPoints == null || item.GrabPoints.Count == 0) continue;
                if (item.GetComponent<BedroomJoint>() || item.GetComponent<SealLever>() ||
                    (leftRay && leftRay.IsPulling(item)) || (rightRay && rightRay.IsPulling(item))) return false;
            }

            // Activate colliders for the destination check within this same frame.
            destination.SetActive(true);
            if (TryGetComponent<BedroomMovement>(out var movement) && !movement.CanArrive(offset))
            {
                destination.SetActive(false);
                return false;
            }
            if (leftRay) leftRay.ClearRoomTarget();
            if (rightRay) rightRay.ClearRoomTarget();
            foreach (var item in items)
            {
                if (item.GrabPoints == null || item.GrabPoints.Count == 0) continue;
                // Reparent while both sides are active to preserve Meta's selection.
                item.transform.SetParent(destination.transform, true);
                item.transform.position += offset;
                if (item.TryGetComponent<ReadableLetter>(out var note)) note.ChangeFloor(offset);
            }
            transform.position += offset;
            if (puzzle) puzzle.Travel(offset, true);
            origin.SetActive(false);
            if (movement) movement.IgnoreHeldObjects(destination);
            if (clock) { clock.Play(); clock.SetScheduledEndTime(AudioSettings.dspTime + 2.1); }
            if (snap) snap.Play();
            upstairs = !upstairs;
            nextJump = Time.time + .45f;
            Physics.SyncTransforms();
            return true;
        }
    }
}