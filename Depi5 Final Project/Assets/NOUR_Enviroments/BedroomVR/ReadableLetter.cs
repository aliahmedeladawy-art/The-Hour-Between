using UnityEngine;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;

namespace Nour.Bedroom
{
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas), typeof(BoxCollider))]
    [RequireComponent(typeof(Rigidbody), typeof(Grabbable))]
    public sealed class ReadableLetter : MonoBehaviour
    {
        public BedroomLetter story;
        public BedroomJoint tray;
        Rigidbody body;
        Grabbable grab;
        Vector3 home;
        Quaternion flat;
        bool loose, held;
        float restFloor;
        [SerializeField, Range(.22f,.6f)] float readingWidth = .46f;
        Vector3 originalScale;
        float enlargement;
        public bool Held => grab && grab.GrabPoints != null && grab.GrabPoints.Count > 0;
        public bool Available => loose || !story || story.CanTake(this);

        void Reset() => Prepare();
        [ContextMenu("Set up physical page")]
        public void Prepare()
        {
            GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)transform;
            var box = GetComponent<BoxCollider>();
            box.center = rect.rect.center;
            box.size = new Vector3(rect.rect.width, rect.rect.height, 28);
            box.isTrigger = false;
            body = GetComponent<Rigidbody>();
            body.mass = .04f;
            body.isKinematic = true;
            body.useGravity = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            grab = GetComponent<Grabbable>();
            grab.InjectOptionalRigidbody(body);
            var near = GetComponent<GrabInteractable>();
            if (!near) near = gameObject.AddComponent<GrabInteractable>();
            near.InjectRigidbody(body);
            near.InjectOptionalPointableElement(grab);
            var hand = GetComponent<HandGrabInteractable>();
            if (!hand) hand = gameObject.AddComponent<HandGrabInteractable>();
            hand.InjectRigidbody(body);
            hand.InjectOptionalPointableElement(grab);
        }
        void Awake()
        {
            Prepare();
            home = tray ? tray.transform.InverseTransformPoint(transform.position) : transform.position;
            flat = transform.rotation;
            restFloor = transform.position.y - 1.8f;
            originalScale = transform.localScale;
            var width = ((RectTransform)transform).rect.width * Mathf.Abs(transform.lossyScale.x);
            enlargement = Mathf.Clamp(readingWidth / Mathf.Max(.01f,width), 1f, 3f);
        }

        internal void ChangeFloor(Vector3 offset)
        {
            restFloor += offset.y;
            home = transform.position;
            tray = null;
            loose = true;
        }

        void LateUpdate()
        {
            bool selected = Held;
            if (selected || held) transform.localScale = selected ? originalScale * enlargement : originalScale;
            if (selected && !held)
            {
                loose = true;
                if (story) story.Collected(this);
            }
            if (!selected && held)
            {
                body.isKinematic = false;
                body.linearVelocity = body.angularVelocity = Vector3.zero;
            }
            held = selected;
            if (held) return;
            if (loose && body.position.y < restFloor)
            {
                loose = false;
                body.isKinematic = true;
                body.rotation = flat;
            }
            if (!loose)
            {
                body.position = tray ? tray.transform.TransformPoint(home) : home;
                GetComponent<BoxCollider>().enabled = Available;
            }
        }
    }
}