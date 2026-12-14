using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEngine;

namespace Nour.Bedroom
{
    // One instance on each controller. Index trigger is independent of Meta's close grip.
    public sealed class BedroomRay : MonoBehaviour
    {
        [SerializeField] bool left;
        [SerializeField] LineRenderer beam;
        [SerializeField] MeshRenderer tip;
        [SerializeField] Material focused;
        [SerializeField] GrabInteractor nearGrab;
        [SerializeField, Min(.5f)] float reach = 8f;
        [SerializeField, Min(1)] float pullSpeed = 8f;
        [SerializeField, Min(.05f)] float holdDistance = .18f;
        public BedroomPuzzle puzzle;
        BedroomTeleport teleport;
        Material idle;
        Grabbable hover, carried;
        GrabInteractable direct;
        HandGrabInteractable hand;
        Quaternion offset;
        Pose pointer;
        bool arrived, pressed, pageHeld;
        SealLever pulling;
        Plane dragPlane;

        void ReleaseLever()
        {
            if (pulling) pulling.LetGo(this);
            pulling = null;
        }
        int PointerId => GetInstanceID();

        // Both controllers may point at the same mesh. Restore its original block only
        // when the last pointer leaves, without editing the shared material.
        sealed class Highlight
        {
            public int count;
            public readonly List<(Renderer mesh, int slot, MaterialPropertyBlock original)> slots = new();
        }
        static readonly Dictionary<Grabbable, Highlight> highlights = new();

        void Awake()
        {
            teleport = GetComponentInParent<BedroomTeleport>();
            idle = beam.sharedMaterial;
            Show(false);
        }

        void LateUpdate()
        {
            var side = left ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
            var trigger = left ? OVRInput.RawButton.LIndexTrigger : OVRInput.RawButton.RIndexTrigger;
            bool tracked = OVRInput.IsControllerConnected(side) && OVRInput.GetControllerOrientationTracked(side);
            var active = OVRInput.GetActiveController();
            tracked &= (active & (left ? OVRInput.Controller.LHand : OVRInput.Controller.RHand)) == 0
                       || (active & side) != 0;
            Step(tracked, OVRInput.Get(trigger), transform.position, transform.rotation, Time.deltaTime);
        }

        readonly RaycastHit[] hits = new RaycastHit[48];
        readonly RaycastHit[] nearby = new RaycastHit[64];
        bool ToggleItem => carried && puzzle && (carried == puzzle.key || carried == puzzle.Pomander || pageHeld);

        internal void Drop(Grabbable item)
        {
            if (item && carried == item) Release();
        }

        bool Trace(Vector3 origin, Vector3 forward, float distance, out RaycastHit best)
        {
            best = default;
            int count = Physics.RaycastNonAlloc(origin, forward, hits, distance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance >= nearest || (carried && hit.collider.transform.IsChildOf(carried.transform))) continue;
                best = hit;
                nearest = hit.distance;
            }
            return best.collider != null;
        }

        Grabbable Resolve(RaycastHit hit, out BedroomChest locked)
        {
            locked = null;
            var rb = hit.rigidbody;
            Grabbable item = rb ? rb.GetComponent<Grabbable>() : null;
            if (puzzle)
            {
                if (hit.transform.IsChildOf(puzzle.dial.transform))
                    item = puzzle.drawer.GetComponent<Grabbable>();
                if (puzzle.Held)
                    foreach (var chest in puzzle.chests)
                        if (!chest.past && !chest.IsOpen && (rb == chest.padlock || hit.collider.transform.IsChildOf(chest.transform)))
                        {
                            locked = chest;
                            return chest.lid.GetComponent<Grabbable>();
                        }
                foreach (var chest in puzzle.chests)
                {
                    if (!chest.isActiveAndEnabled) continue;
                    if (hit.collider.transform.IsChildOf(chest.lid.transform) ||
                        (chest.lid.Opening < .1f && hit.collider.transform.IsChildOf(chest.transform)))
                    {
                        item = chest.lid.GetComponent<Grabbable>();
                        if (carried == puzzle.Pomander && carried && item.GrabPoints != null &&
                            item.GrabPoints.Count == 0) return item;
                        break;
                    }
                }
                if (item && item.TryGetComponent<ReadableLetter>(out var page) && !page.Available) return null;
                if (item == puzzle.key && !puzzle.KeyAccessible) return null;
            }
            if (item && item.GetComponent<SealLever>()) return null;
            if (carried || !item || !item.isActiveAndEnabled || item.GrabPoints == null ||
                item.GrabPoints.Count != 0) return null;
            return item;
        }

        Grabbable Target(Vector3 start, Vector3 forward, out Vector3 end, out bool hit, out BedroomChest locked)
        {
            hit = Trace(start, forward, reach, out var surface);
            end = hit ? surface.point : start + forward * reach;
            locked = null;
            var directHit = hit ? Resolve(surface, out locked) : null;
            if (locked || (directHit && directHit.GetComponent<BedroomJoint>())) return directHit;
            // A widening tolerance capped at 16 cm. Recheck visibility with a thin ray
            // so the assist cannot pull items through a closed drawer or a wall.
            float best = float.PositiveInfinity;
            var result = directHit;
            int count = Physics.SphereCastNonAlloc(start, .16f, forward, nearby, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var h = nearby[i];
                var item = Resolve(h, out var chest);
                if (!item || (directHit && item != directHit)) continue;
                Vector3 center = h.collider.bounds.center;
                float depth = Vector3.Dot(center - start, forward);
                if (depth < .025f || depth > reach) continue;
                Vector3 onRay = start + forward * depth;
                Vector3 edge = h.collider is MeshCollider mesh && !mesh.convex
                    ? h.point : h.collider.ClosestPoint(onRay);
                float error = Vector3.Distance(edge, onRay);
                float tolerance = Mathf.Clamp(depth * .06f, .05f, .16f);
                float score = error / tolerance + .025f * depth;
                if (item == hover) score *= .75f;
                if (error > tolerance || score >= best) continue;
                if (!Trace(start, (center - start).normalized, reach, out var visible) ||
                    Resolve(visible, out var actual) != item || actual != chest) continue;
                best = score;
                result = item;
                locked = chest;
                hit = true;
                end = visible.point;
            }
            return result;
        }

        void Step(bool tracked, bool down, Vector3 origin, Quaternion rotation, float dt)
        {
            bool click = down && !pressed;
            pressed = down;
            if (pulling)
            {
                var ray = new Ray(origin, rotation * Vector3.forward);
                if (!tracked || !down || puzzle.letter.Busy || puzzle.keypad.gameObject.activeSelf)
                    ReleaseLever();
                else
                {
                    if (dragPlane.Raycast(ray, out float distance) && distance <= reach)
                        pulling.Pull(this, ray.GetPoint(distance));
                    Draw(origin+ray.direction*.055f,pulling.transform.position,true);
                    return;
                }
            }
            if (!tracked || (!carried && nearGrab && nearGrab.HasSelectedInteractable))
            {
                Release();
                Show(false);
                return;
            }
            var forward = rotation * Vector3.forward;
            if (carried && !down && !ToggleItem) Release();
            var story = puzzle ? puzzle.letter : null;
            if ((story && story.Busy) || (!left && teleport && teleport.Busy)) Show(false);
            else if (!carried || ToggleItem)
            {
                Vector3 start = origin + forward * .055f;
                bool panel = puzzle && puzzle.keypad.gameObject.activeSelf;
                if (panel)
                {
                    puzzle.Point(new Ray(start, forward), click, out var button);
                    Aim(null);
                    Draw(start, button, true);
                }
                else
                {
                    bool hasHit = Trace(start, forward, reach, out var wall);
                    if (story && hasHit && story.PointAtHint(wall.collider.transform, click))
                    {
                        Aim(null);
                        Draw(start, wall.point, true);
                        goto MoveItem;
                    }
                    if (story && hasHit && wall.collider.transform.IsChildOf(story.board))
                    {
                        var panelPoint = story.board.InverseTransformPoint(wall.point);
                        int slot = Mathf.Clamp(Mathf.RoundToInt(panelPoint.x / .3264f + 1.5f),0,3);
                        var lever = story.levers[slot];
                        Aim(null);
                        Draw(start, lever.transform.position, true);
                        if (story.Solved) story.Offer("Unlocked   /   Open the door",7);
                        else if (!story.HasDiagram) story.Offer("Find the drawing first",7);
                        else if (carried) story.Offer("Use a free hand",7);
                        else
                        {
                            story.Offer("Hold Trigger   /   Keep dragging to change direction",7);
                            if (click && lever.Take(this,wall.point))
                            {
                                pulling = lever;
                                dragPlane = new Plane(story.board.forward,wall.point);
                            }
                        }
                        goto MoveItem;
                    }
                    var candidate = Target(start, forward, out var end, out var hit, out var locked);
                    if (story)
                    {
                        if (locked) story.Offer("Trigger   /   Unlock chest", 7);
                        else if (candidate && candidate.TryGetComponent<BedroomJoint>(out var lid) && lid.chest) story.Describe(lid);
                        else if (carried == puzzle.Pomander) story.Offer("A / X   Change time      Trigger   Drop", 4);
                        else if (pageHeld) story.Offer("Trigger   /   Drop page", 4);
                        else if (carried == puzzle.key) story.Offer("Trigger   Unlock chest or drop key", 4);
                        else if (candidate && candidate.GetComponent<ReadableLetter>()) story.Offer("Trigger   /   Take page", 6);
                        else if (candidate && candidate.TryGetComponent<BedroomJoint>(out var part)) story.Describe(part);
                        else if (candidate) story.Offer(candidate == puzzle.Pomander || candidate == puzzle.key ?
                            "Trigger   /   Pick up" : "Hold trigger   /   Grab", 3);
                    }
                    Aim(candidate);
                    Draw(start, end, hit);
                    if (click)
                    {
                        if (locked)
                        {
                            locked.TryKey(locked.padlock.worldCenterOfMass);
                            return;
                        }
                        if (candidate && candidate.TryGetComponent<BedroomJoint>(out var cover) && cover.chest)
                        {
                            cover.Toggle();
                            goto MoveItem;
                        }
                        if (carried) { Release(); return; }
                        if (!candidate) return;
                        if (candidate.TryGetComponent<BedroomJoint>(out var joint))
                        {
                            joint.Toggle();
                            return;
                        }
                        PickUp(candidate, rotation);
                    }
                }
            }
            MoveItem:
            if (!carried) return;
            var goal = origin + forward * holdDistance;
            if (pageHeld) goal += rotation * Vector3.up * .14f;
            else if (ToggleItem) goal -= rotation * Vector3.up * .095f;
            pointer.position = arrived ? goal : Vector3.MoveTowards(pointer.position, goal, pullSpeed * dt);
            pointer.rotation = rotation * offset;
            Send(PointerEventType.Move);
            arrived |= (pointer.position - goal).sqrMagnitude < .0001f;
        }

        void Draw(Vector3 start, Vector3 end, bool hit)
        {
            Show(true);
            beam.SetPosition(0, start);
            beam.SetPosition(1, end);
            tip.enabled = hit;
            if (!hit) return;
            var delta = end - start;
            tip.transform.position = end - delta.normalized * .008f;
            tip.transform.localScale = Vector3.one * Mathf.Clamp(delta.magnitude * .008f, .012f, .045f);
        }

        void PickUp(Grabbable item, Quaternion rotation)
        {
            Show(false);
            carried = item;
            arrived = false;
            // Reserve the object so the other hand cannot claim it in transit.
            direct = item.GetComponent<GrabInteractable>();
            hand = item.GetComponent<HandGrabInteractable>();
            if (direct) direct.enabled = false;
            if (hand) hand.enabled = false;
            pointer = new Pose(item.transform.position, item.transform.rotation);
            pageHeld = item.GetComponent<ReadableLetter>() != null;
            offset = Quaternion.Inverse(rotation) * (pageHeld ?
                Quaternion.LookRotation(transform.position + transform.forward*holdDistance - puzzle.eyes.position, puzzle.eyes.up)
                : pointer.rotation);
            Send(PointerEventType.Hover);
            Send(PointerEventType.Select);
        }

        void Send(PointerEventType kind) =>
            carried.ProcessPointerEvent(new PointerEvent(PointerId, kind, pointer));

        void Release()
        {
            if (!carried) return;
            pointer.position = carried.transform.position;
            Send(PointerEventType.Unselect);
            Send(PointerEventType.Unhover);
            if (direct) direct.enabled = true;
            if (hand) hand.enabled = true;
            carried = null;
            pageHeld = false;
            arrived = false;
        }

        public bool IsPulling(Grabbable item) => carried == item && !arrived;

        void Show(bool visible)
        {
            beam.enabled = visible;
            if (visible) return;
            tip.enabled = false;
            Aim(null);
        }

        void Aim(Grabbable target)
        {
            if (hover == target) return;
            if (hover && highlights.TryGetValue(hover, out var old) && --old.count == 0)
            {
                foreach (var entry in old.slots)
                    if (entry.mesh) entry.mesh.SetPropertyBlock(entry.original, entry.slot);
                highlights.Remove(hover);
            }
            hover = target;
            beam.sharedMaterial = tip.sharedMaterial = target ? focused : idle;
            if (!target) return;
            if (highlights.TryGetValue(target, out var current))
            {
                current.count++;
                return;
            }
            current = new Highlight { count = 1 };
            highlights.Add(target, current);
            var bright = new MaterialPropertyBlock();
            foreach (var mesh in target.GetComponentsInChildren<MeshRenderer>())
            {
                if (puzzle && mesh.transform.IsChildOf(puzzle.dial.transform)) continue;
                var slots = mesh.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    var mat = slots[i];
                    if (!mat) continue;
                    var original = new MaterialPropertyBlock();
                    mesh.GetPropertyBlock(original, i);
                    current.slots.Add((mesh, i, original.isEmpty ? null : original));
                    mesh.GetPropertyBlock(bright, i);
                    var tint = new Color(3f, 2.15f, .95f, 1);
                    if (mat.HasProperty("_BaseColor")) bright.SetColor("_BaseColor", tint);
                    if (mat.HasProperty("_Color")) bright.SetColor("_Color", tint);
                    if (mat.HasProperty("_EmissionColor")) bright.SetColor("_EmissionColor", focused.color);
                    mesh.SetPropertyBlock(bright, i);
                }
            }
        }

        internal void ClearRoomTarget()
        {
            ReleaseLever();
            Show(false);
        }

        void OnDisable()
        {
            Release();
            if (beam && tip) Show(false);
            ReleaseLever();
            pressed = false;
        }
    }
}