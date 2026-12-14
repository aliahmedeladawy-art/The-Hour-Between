using UnityEngine;
using Oculus.Interaction;

namespace Nour.Bedroom
{
    // Board local +X is right, +Y up. A pull travels through the centre of the cross.
    public sealed class SealLever : MonoBehaviour, ITransformer
    {
        public BedroomLetter story;
        public int index;
        public int direction;
        public Vector3 centre;
        public float travel = .09248f;
        public float detent = .034f;
        public AudioSource latch;
        IGrabbable grab;
        object owner;
        Vector2 anchor, current, from, target;
        float progress;
        bool moving, throughCentre;
        public bool Seated => !moving;

        void Awake() => current = target = BedroomLetter.Directions[direction] * travel;

        public bool Take(object source, Vector3 point)
        {
            if (owner != null || story.Solved || !story.HasDiagram || story.Busy) return false;
            owner = source;
            anchor = transform.parent.InverseTransformPoint(point);
            return true;
        }

        public void Pull(object source, Vector3 point)
        {
            if (!ReferenceEquals(owner, source) || story.Solved || story.Busy) return;
            Vector2 pos = transform.parent.InverseTransformPoint(point);
            Vector2 delta = pos - anchor;
            Vector2 axis = BedroomLetter.Directions[direction];
            float along = Vector2.Dot(delta, axis);
            float across = (direction & 1) == 0 ? delta.x : delta.y;
            float threshold = Mathf.Max(.012f, detent);

            // Follow the end of a stroke. Reversing never has to undo excess travel.
            if (along > 0 && along >= Mathf.Abs(across) * .8f)
            {
                if (along > .004f) anchor = pos;
                return;
            }
            int next;
            // A diagonal pull from a side notch towards the top is a turn, not a reversal.
            if (Mathf.Abs(across) >= threshold && Mathf.Abs(across) >= -along * .55f)
                next = (direction & 1) == 0 ? (across > 0 ? 1 : 3) : (across > 0 ? 0 : 2);
            else if (-along >= threshold && Mathf.Abs(across) < -along * .55f)
                next = (direction + 2) % 4;
            else return;

            anchor = pos;
            from = current;
            direction = next;
            target = BedroomLetter.Directions[next] * travel;
            throughCentre = Vector2.Dot(from, target) <= 0;
            progress = 0;
            moving = true;
        }

        public void LetGo(object source)
        {
            if (ReferenceEquals(owner, source)) owner = null;
        }

        void OnDisable() => owner = null;

        void Update()
        {
            if (!moving) return;
            progress = Mathf.Min(1, progress + Time.deltaTime / .16f);
            float distance = Mathf.SmoothStep(0, 1, progress);
            if (throughCentre)
            {
                float length = from.magnitude;
                float path = (length + travel) * distance;
                current = path < length ? Vector2.MoveTowards(from, Vector2.zero, path)
                                        : Vector2.MoveTowards(Vector2.zero, target, path - length);
            }
            else current = Vector2.Lerp(from, target, distance);
            if (progress >= 1) current = target;
            transform.localPosition = centre + (Vector3)current;
            if (progress < 1) return;
            moving = false;
            if (latch) latch.Play();
            story.CheckSeals();
        }

        public void Initialize(IGrabbable grabbable) => grab = grabbable;
        public void BeginTransform()
        {
            if (grab.GrabPoints.Count > 0) Take(grab,grab.GrabPoints[0].position);
        }
        public void UpdateTransform()
        {
            if (grab.GrabPoints.Count > 0) Pull(grab,grab.GrabPoints[0].position);
        }
        public void EndTransform() => LetGo(grab);
    }
}