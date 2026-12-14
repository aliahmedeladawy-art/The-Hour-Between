using UnityEngine;

namespace Nour.Bedroom
{
    public sealed class BedroomChest : MonoBehaviour
    {
        public BedroomJoint lid;
        public Rigidbody padlock;
        public Collider keyBody;
        public AudioSource unlock;
        public Vector3 outward;
        internal event System.Action Unlocked;
        public BedroomChest past;
        bool unlocked;
        public bool IsOpen => unlocked;

        public bool WasOpened { get; private set; }

        void LateUpdate()
        {
            if (unlocked && lid.Opening >= .6f) WasOpened = true;
            if (!past || unlocked || !past.WasOpened) return;
            unlocked = true;
            padlock.gameObject.SetActive(false);
        }

        public bool TryKey(Vector3 position)
        {
            if (past || IsOpen || (position-padlock.worldCenterOfMass).sqrMagnitude > .19f*.19f) return false;
            unlocked = true;
            unlock.Play();
            // Clear the hasp before releasing, even with the key pressed against it.
            var metal = padlock.GetComponent<Collider>();
            if (keyBody) Physics.IgnoreCollision(metal, keyBody);
            foreach (var part in GetComponentsInChildren<Collider>())
                if (part != metal) Physics.IgnoreCollision(metal, part);
            padlock.position += outward * .038f;
            padlock.isKinematic = false;
            padlock.useGravity = true;
            padlock.linearVelocity = outward*.58f + Vector3.up*.22f;
            padlock.angularVelocity = Vector3.Cross(Vector3.up,outward)*4;
            Unlocked?.Invoke();
            Invoke(nameof(Lift), .36f);
            Invoke(nameof(RestoreContacts), .75f);
            return true;
        }

        void RestoreContacts()
        {
            var metal = padlock.GetComponent<Collider>();
            if (keyBody) Physics.IgnoreCollision(metal, keyBody, false);
            foreach (var part in GetComponentsInChildren<Collider>())
                if (part != metal) Physics.IgnoreCollision(metal, part, false);
        }

        void Lift() => lid.Open();
    }
}