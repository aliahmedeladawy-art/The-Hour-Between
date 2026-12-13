using UnityEngine;
using UnityEngine.Events;
using Oculus.Interaction;

namespace HoursBetween
{
    public sealed class DiningTarget : MonoBehaviour
    {
        public string prompt;
        public AudioSource effects;
        public AudioClip useSound, putBackSound;
        [Range(0,1)] public float volume = .4f;
        public void Play(AudioClip clip)
        {
            if (effects && clip) effects.PlayOneShot(clip, volume);
        }
        public BoxCollider hit;
        public RayInteractable ray;
        public UnityEvent onUse = new();
        [TextArea] public string feedback;
        [Min(0)] public float seconds = 4;
        Grabbable pickup;
        void Awake() => TryGetComponent(out pickup);

        public bool Hovered => ray ? ray.State == InteractableState.Hover
                                  : pickup && pickup.PointsCount > 0;

        public void Use()
        {
            if (!isActiveAndEnabled) return;
            Play(useSound);
            onUse.Invoke();
        }
    }
}

