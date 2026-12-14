using Oculus.Interaction;
using UnityEngine;

namespace Nour.Bedroom
{
    // The body lives at its hinge (or at the centre of a sliding tray).
    public sealed class BedroomJoint : MonoBehaviour, ITransformer
    {
        [SerializeField] Vector3 axis;
        [SerializeField] float range;
        [SerializeField] bool hinge;
        [SerializeField, Range(0, 1)] float initialOpening;
        Vector3 origin, initialHand;
        float amount, startAmount, goal, startTime;
        bool held, dragged;
        IGrabbable source;
        public BedroomPuzzle puzzle;
        public AudioSource motion;
        public float Opening => amount;
        int direction;
        float lastSound = -10f;
        public BedroomChest chest;
        public BedroomLetter story;
        bool Blocked() => (story && !story.Allows(this)) || (chest && !chest.IsOpen) || (puzzle && !puzzle.Allow(this));
        public void Open() { held = false; goal = 1; }

        public void Configure(Vector3 direction, float travel, bool rotating, float initial = 0f)
        {
            origin = transform.position;
            axis = direction.normalized;
            range = travel;
            hinge = rotating;
            initialOpening = Mathf.Clamp01(initial);
            Apply(initialOpening);
            goal = amount;
        }

        void Awake()
        {
            amount = goal = initialOpening;
            origin = hinge ? transform.position : transform.position - axis * (range * amount);
        }

        public void Initialize(IGrabbable grabbable) => source = grabbable;

        public void BeginTransform()
        {
            if (Blocked() || source.GrabPoints.Count == 0) return;
            held = true;
            dragged = false;
            initialHand = source.GrabPoints[0].position;
            startAmount = goal = amount;
            startTime = Time.time;
        }

        public void UpdateTransform()
        {
            if (!held || source.GrabPoints.Count == 0) return;
            var hand = source.GrabPoints[0].position;
            float delta = hinge
                ? Vector3.SignedAngle(Vector3.ProjectOnPlane(initialHand - origin, axis),
                                      Vector3.ProjectOnPlane(hand - origin, axis), axis)
                : Vector3.Dot(hand - initialHand, axis);
            if (Mathf.Abs(delta) > (hinge ? 5f : 0.018f)) dragged = true;
            if (dragged) Apply(startAmount + delta / range);
        }

        public void EndTransform()
        {
            if (!held) return;
            held = false;
            // Quick grip toggles. A deliberate pull leaves the joint where released.
            goal = !dragged && Time.time - startTime < 0.4f ? (amount < .5f ? 1 : 0) : amount;
        }

        float lastLidPress = -1f;

        public void Toggle()
        {
            if (held || Blocked()) return;
            // A single squeeze can produce a click from each controller.
            if (chest && Time.unscaledTime - lastLidPress < .25f) return;
            lastLidPress = Time.unscaledTime;
            goal = goal < .5f ? 1f : 0f;
        }

        void Update()
        {
            if (!held && amount != goal)
                Apply(Mathf.MoveTowards(amount, goal, Time.deltaTime * (hinge ? 1.8f : 2.6f)));
        }

        void Apply(float value)
        {
            float previous = amount;
            amount = Mathf.Clamp01(value);
            if (Application.isPlaying && motion && previous != amount)
            {
                int sign = amount > previous ? 1 : -1;
                if ((sign != direction || previous == 0 || previous == 1) && Time.time - lastSound > .23f)
                {
                    motion.Play();
                    lastSound = Time.time;
                }
                direction = sign;
            }
            if (hinge) transform.rotation = Quaternion.AngleAxis(range * amount, axis);
            else transform.position = origin + axis * (range * amount);
        }
    }
}