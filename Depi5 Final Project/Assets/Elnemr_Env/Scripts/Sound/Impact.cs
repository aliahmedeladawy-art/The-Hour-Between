using UnityEngine;

namespace Elnemr
{
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class Impact : MonoBehaviour
    {
        public bool aged;
        [Tooltip("Semantic prop name or material. Defaults to the object name.")]
        public string kind;
        [Min(0f)] public float minimumSpeed = .42f;
        [Min(.025f)] public float cooldown = .11f;
        [Range(0f, 1f)] public float gain = .83f;

        string category;
        Rigidbody body;
        AudioClip previous;
        float next;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            string id = (string.IsNullOrWhiteSpace(kind) ? gameObject.name : kind).ToLowerInvariant();
            if (id.Contains("stone") || id.Contains("stat") || id.Contains("guard") || id.Contains("marble"))
                category = "stone";
            else if (id.Contains("box") || id.Contains("chest") || id.Contains("trunk"))
                category = "box";
            else if (id.Contains("watch") || id.Contains("mander") || id.Contains("key") ||
                     id.Contains("brass") || id.Contains("lamp") || id.Contains("metal") || id.Contains("iron"))
                category = "metal";
            else if (id.Contains("fuse") || id.Contains("rattle") || id.Contains("clock"))
                category = "rattle";
            else if (id.Contains("glass") || id.Contains("cup") || id.Contains("ceramic") || id.Contains("vase"))
                category = "ceramic";
            else if (id.Contains("paper") || id.Contains("note") || id.Contains("letter") || id.Contains("book"))
                category = "paper";
            else category = body.mass > 3f || id.Contains("heavy") ? "heavy" : "wood";
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!isActiveAndEnabled || Time.time < next || collision.contactCount == 0) return;
            var contact = collision.GetContact(0);
            float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal));
            if (speed < minimumSpeed) return;
            next = Time.time + cooldown;
            float energy = Mathf.Clamp01((speed - minimumSpeed) * Mathf.Sqrt(Mathf.Clamp(body.mass, .2f, 3f)) / 4f);
            string surface = category;
            if (category == "wood")
            {
                var other = collision.collider.name;
                if (other.Contains("Floor", System.StringComparison.OrdinalIgnoreCase))
                    surface = "floor";
                else if (other.Contains("Desk", System.StringComparison.OrdinalIgnoreCase) ||
                         other.Contains("Table", System.StringComparison.OrdinalIgnoreCase))
                    surface = "desk";
            }
            HourAudio.Strike(surface, contact.point, gain * Mathf.Lerp(.13f, 1f, energy), aged, ref previous);
        }
    }
}
