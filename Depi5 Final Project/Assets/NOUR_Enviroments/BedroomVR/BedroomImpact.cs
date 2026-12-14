using UnityEngine;

namespace Nour.Bedroom
{
    [RequireComponent(typeof(AudioSource), typeof(Rigidbody))]
    public sealed class BedroomImpact : MonoBehaviour
    {
        public AudioClip[] variations;
        int sample = -1;
        AudioSource sound;
        Rigidbody body;
        float next;
        void Awake()
        {
            body = GetComponent<Rigidbody>();
            sound = GetComponent<AudioSource>();
            next = Time.time + .45f;
        }

        void OnCollisionEnter(Collision hit)
        {
            if (body.isKinematic || Time.time < next || hit.contactCount == 0) return;
            float speed = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, hit.GetContact(0).normal));
            if (speed < .85f) return;
            next = Time.time + .48f;
            var clip = sound.clip;
            if (variations != null && variations.Length > 0)
            {
                sample = (sample + Random.Range(1, Mathf.Max(2, variations.Length))) % variations.Length;
                clip = variations[sample];
            }
            sound.pitch = Random.Range(.94f, 1.06f);
            if (clip) sound.PlayOneShot(clip, Mathf.Clamp(speed / 4f, .18f, .9f));
        }
    }
}