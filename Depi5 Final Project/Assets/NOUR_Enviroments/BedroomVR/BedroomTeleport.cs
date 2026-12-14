using UnityEngine;
using UnityEngine.AI;
using Oculus.Interaction;

namespace Nour.Bedroom
{
    // Aim before the interaction rays update. The right trigger cancels instead of grabbing.
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(BedroomMovement), typeof(BedroomPuzzle))]
    public sealed class BedroomTeleport : MonoBehaviour
    {
        public BedroomRay pointer;
        public Collider[] ground;
        public LineRenderer arc, ring;
        public Material allowed, blocked;

        BedroomMovement movement;
        BedroomPuzzle puzzle;
        NavMeshPath path;
        readonly RaycastHit[] hits = new RaycastHit[16];
        const int Walkable = 1;
        const int Steps = 40;
        bool aiming;
        int consumed = -1;
        internal bool Busy => aiming || consumed == Time.frameCount;

        void Awake()
        {
            movement = GetComponent<BedroomMovement>();
            puzzle = GetComponent<BedroomPuzzle>();
            path = new NavMeshPath();
            Hide();
        }

        void LateUpdate()
        {
            var hand = OVRInput.Controller.RTouch;
            bool tracked = OVRInput.IsControllerConnected(hand) &&
                OVRInput.GetControllerOrientationTracked(hand) && OVRInput.GetControllerPositionTracked(hand);
            const OVRInput.RawButton stick = OVRInput.RawButton.RThumbstick;
            Step(tracked, OVRInput.GetDown(stick), OVRInput.GetUp(stick),
                OVRInput.Get(OVRInput.RawButton.RIndexTrigger));
        }

        void Step(bool tracked, bool press, bool release, bool cancel)
        {
            if (!aiming && !press) return;
            if (!tracked || cancel || !pointer || !pointer.isActiveAndEnabled ||
                (puzzle.letter && puzzle.letter.Busy) ||
                puzzle.keypad.gameObject.activeSelf || !movement.enabled)
            {
                if (aiming) Hide();
                return;
            }
            aiming = true;
            bool valid = Aim(pointer.transform.position, pointer.transform.forward, out var offset);
            if (puzzle.letter) puzzle.letter.Offer(valid ?
                "Release stick to teleport   /   Trigger cancels" : "Aim at clear floor   /   Trigger cancels", 12);
            if (!release) return;
            Hide();
            if (!valid) return;
            transform.position += offset;
            if (Held(puzzle.Pomander)) puzzle.Pomander.transform.position += offset;
            puzzle.Travel(offset);
            Physics.SyncTransforms();
        }

        static bool Held(Grabbable item) => item && item.GrabPoints != null && item.GrabPoints.Count > 0;

        bool Segment(Vector3 start, Vector3 delta, out RaycastHit hit)
        {
            hit = default;
            float nearest = float.PositiveInfinity;
            int count = Physics.RaycastNonAlloc(start, delta.normalized, hits, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var h = hits[i];
                if (h.distance >= nearest || h.collider.transform.IsChildOf(transform)) continue;
                if (h.rigidbody && h.rigidbody.TryGetComponent<Grabbable>(out var item) && Held(item)) continue;
                nearest = h.distance;
                hit = h;
            }
            return hit.collider;
        }

        bool Aim(Vector3 origin, Vector3 direction, out Vector3 offset)
        {
            offset = default;
            arc.enabled = true;
            arc.positionCount = Steps + 1;
            var start = origin + direction * .055f;
            var last = start;
            arc.SetPosition(0, start);
            bool valid = false;
            for (int i = 1; i <= Steps; i++)
            {
                float t = i * .04f;
                var p = start + direction * (7f * t) + Vector3.down * (6f * t * t);
                if (Segment(last, p - last, out var hit))
                {
                    arc.SetPosition(i, hit.point);
                    arc.positionCount = i + 1;
                    valid = Destination(hit, out offset);
                    if (valid) ring.transform.position = hit.point + Vector3.up * .025f;
                    break;
                }
                arc.SetPosition(i, p);
                last = p;
            }
            arc.sharedMaterial = valid ? allowed : blocked;
            ring.enabled = valid;
            return valid;
        }

        bool Destination(RaycastHit hit, out Vector3 offset)
        {
            offset = default;
            var from = transform.position;
            if (hit.normal.y < .85f || Mathf.Abs(hit.point.y - from.y) > .12f ||
                System.Array.IndexOf(ground, hit.collider) < 0) return false;
            if (!NavMesh.SamplePosition(hit.point, out var end, .09f, Walkable) ||
                !NavMesh.SamplePosition(from, out var start, .7f, Walkable)) return false;
            offset = Vector3.ProjectOnPlane(end.position - from, Vector3.up);
            if (offset.sqrMagnitude < .09f || !movement.CanArrive(offset)) return false;
            return NavMesh.CalculatePath(start.position, end.position, Walkable, path)
                && path.status == NavMeshPathStatus.PathComplete;
        }

        void Hide()
        {
            if (aiming) consumed = Time.frameCount;
            aiming = false;
            if (arc) arc.enabled = false;
            if (ring) ring.enabled = false;
        }

        void OnDisable() => Hide();
        void OnApplicationFocus(bool focus) { if (!focus) Hide(); }
    }
}