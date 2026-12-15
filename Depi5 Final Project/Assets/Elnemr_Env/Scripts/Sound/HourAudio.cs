using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Elnemr
{
    /// <summary>Shared sound bank under Audio. Clip order doesn't matter.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-500)]
    public sealed class HourAudio : MonoBehaviour
    {
        [Tooltip("Mono files named surface_NN, e.g. stone_01, wood_02.")]
        public AudioClip[] impacts = Array.Empty<AudioClip>();
        [Tooltip("Gameplay cue names match clip names. The optional room clip loops quietly.")]
        public AudioClip[] cues = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float effectsGain = .78f;
        [Range(0f, 1f)] public float roomGain = .085f;
        [Range(4, 24)] public int effectVoices = 12;

        public AudioSource[] voices = Array.Empty<AudioSource>();
        public AudioSource ambience;

        static HourAudio active;
        readonly Dictionary<string, List<AudioClip>> surfaces = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, AudioClip> signals = new(StringComparer.OrdinalIgnoreCase);
        AudioSource[] pool;
        AudioSource bed;

        void Awake()
        {
            foreach (var clip in impacts)
            {
                if (!clip) continue;
                string key = clip.name.Split('_')[0];
                if (!surfaces.TryGetValue(key, out var options))
                    surfaces.Add(key, options = new List<AudioClip>(4));
                options.Add(clip);
            }
            foreach (var clip in cues)
                if (clip) signals[clip.name] = clip;

            pool = new AudioSource[Mathf.Clamp(effectVoices, 4, 24)];
            for (int i = 0; i < pool.Length; ++i)
                pool[i] = i < voices.Length && voices[i] ? voices[i] : Source($"Clockwork voice {i + 1}");
            if (signals.TryGetValue("room", out var room))
            {
                bed = ambience ? ambience : Source("Room tone");
                bed.clip = room;
                bed.spatialBlend = 0f;
                bed.loop = true;
            }
        }

        AudioSource Source(string label)
        {
            var emitter = new GameObject(label);
            emitter.transform.SetParent(transform, false);
            var source = emitter.AddComponent<AudioSource>();
            Configure(source);
            return source;
        }

        public static void Configure(AudioSource source)
        {
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = .9f;
            source.maxDistance = 9f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
        }

        void OnEnable()
        {
            active = this;
            if (bed)
            {
                bed.volume = roomGain;
                bed.Play();
            }
        }

        void OnDisable()
        {
            if (active == this) active = null;
            if (bed) bed.Stop();
            if (pool == null) return;
            foreach (var source in pool)
                if (source) source.Stop();
        }

        // The last three channels are reserved so a pile of falling props cannot drown out a clue.
        void Emit(AudioClip clip, Vector3 position, float gain, float pitch, bool collision, bool spatial)
        {
            int start = collision ? 0 : pool.Length - 3;
            int count = collision ? pool.Length - 3 : pool.Length;
            AudioSource source = null;
            for (int i = 0; i < count; i++)
            {
                var candidate = pool[(start + i) % pool.Length];
                if (!candidate.isPlaying) { source = candidate; break; }
                if (!source || candidate.volume < source.volume) source = candidate;
            }

            float volume = Mathf.Clamp01(gain * effectsGain);
            if (source.isPlaying && collision && source.volume > volume) return;
            source.Stop();
            source.transform.position = position;
            source.spatialBlend = spatial ? 1f : 0f;
            source.clip = clip;
            source.pitch = pitch;
            source.volume = volume;
            source.Play();
        }

        /// <summary>watch, target, grab, release, snap, button, click, electric, key,
        /// locked, unlock, hinge, creak, break, hint, confirm and complete.</summary>
        public static void Play(string cue, Vector3 pos, float gain = 1f)
        {
            if (!active || string.IsNullOrEmpty(cue) || !active.signals.TryGetValue(cue, out var clip)) return;
            bool spatial = cue != "complete" && cue != "hint" && cue != "click";
            float pitch = spatial && cue != "watch" ? Random.Range(.96f, 1.04f) : 1f;
            active.Emit(clip, pos, gain, pitch, false, spatial);
        }

        internal static void Strike(string material, Vector3 point, float gain, bool aged, ref AudioClip last)
        {
            if (!active || !active.surfaces.TryGetValue(material, out var options)) return;
            int index = Random.Range(0, options.Count);
            if (last == options[index]) index = (index + 1) % options.Count;
            last = options[index];
            active.Emit(last, point, gain, Random.Range(.92f, 1.08f) * (aged ? .88f : 1f), true, true);
        }
    }
}
