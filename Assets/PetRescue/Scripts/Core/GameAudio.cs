using System.Collections.Generic;
using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Plays sound effects and music. Interface sounds are recorded clips from the
    /// catalog; pet voices and the background tune are synthesized from sine waves.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        const int Rate = 22050;
        readonly Dictionary<string, AudioClip> clips = new();
        readonly Dictionary<string, float> gains = new();
        AudioSource sfx, music;

        void Awake()
        {
            Instance = this;
            sfx = gameObject.AddComponent<AudioSource>();
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = 0.16f;
            Synthesize();
            foreach (var sound in PetCatalog.Instance.sounds)
            {
                clips[sound.id] = sound.clip;
                gains[sound.id] = sound.volume;
            }
        }

        public void Play(string id, float volume = 1f)
        {
            if (clips.TryGetValue(id, out var clip))
                sfx.PlayOneShot(clip, volume * gains.GetValueOrDefault(id, 1f));
        }

        /// <summary>A 3D sound in the room, so the player can hear where a pet is.</summary>
        public void PlayAt(string id, Vector3 position, float volume = 1f)
        {
            if (clips.TryGetValue(id, out var clip))
                AudioSource.PlayClipAtPoint(clip, position, volume * gains.GetValueOrDefault(id, 1f));
        }

        public void PlayMusic()
        {
            if (music.isPlaying)
                return;
            music.clip = clips["music"];
            music.Play();
        }

        void Synthesize()
        {
            var d = Buffer(0.65f);
            Tone(d, 0f, 0.3f, 520f, 0.35f, 800f, 6f, true);
            Tone(d, 0.25f, 0.35f, 800f, 0.35f, 520f, 6f, true);
            Make("meow", d);

            d = Buffer(0.45f);
            Tone(d, 0f, 0.12f, 330f, 0.55f, 220f);
            Noise(d, 0f, 0.1f, 0.25f, 0.35f);
            Tone(d, 0.2f, 0.12f, 350f, 0.5f, 230f);
            Noise(d, 0.2f, 0.1f, 0.25f, 0.35f);
            Make("bark", d);

            d = Buffer(0.4f);
            for (int i = 0; i < 3; i++)
                Tone(d, i * 0.11f, 0.08f, 2300f, 0.25f, 3300f);
            Make("chirp", d);

            d = Buffer(0.25f);
            Tone(d, 0f, 0.2f, 1500f, 0.3f, 2300f, 0f, true);
            Make("squeak", d);

            d = Buffer(0.3f);
            Tone(d, 0f, 0.22f, 900f, 0.3f, 600f, 12f, true);
            Make("croak", d);

            d = Buffer(1f);
            Tone(d, 0f, 0.9f, 140f, 0.5f, 80f, 7f, true);
            Tone(d, 0.05f, 0.8f, 210f, 0.2f, 120f, 9f, true);
            Make("blot", d);

            d = Buffer(0.3f);
            Tone(d, 0f, 0.25f, 220f, 0.35f, 640f);
            Make("boing", d);

            // Noise bursts: sniffing, munching, rustling leaves.
            d = Buffer(0.5f);
            for (int i = 0; i < 3; i++)
                Noise(d, i * 0.14f, 0.08f, 0.4f, 0.25f);
            Make("sniff", d);

            d = Buffer(0.5f);
            for (int i = 0; i < 3; i++)
                Noise(d, i * 0.13f, 0.07f, 0.45f, 0.4f);
            Make("munch", d);

            d = Buffer(0.7f);
            Noise(d, 0f, 0.65f, 0.5f, 0.12f);
            Make("rustle", d);

            Make("music", Music());
        }

        /// <summary>Eight bars of a calm bass line with random notes of a major scale on top.</summary>
        static float[] Music()
        {
            const float beat = 60f / 96f;
            var d = Buffer(8 * 4 * beat);
            float[] scale = { 261.6f, 293.7f, 329.6f, 392f, 440f, 523.3f, 587.3f, 659.3f };
            float[] bass = { 130.8f, 110f, 87.3f, 98f };
            var rng = new System.Random(11);
            for (int bar = 0; bar < 8; bar++)
                Tone(d, bar * 4 * beat, 4 * beat * 0.95f, bass[bar % 4], 0.1f, -1f, 0f, true);
            for (int step = 0; step < 64; step++)
                if (rng.NextDouble() < 0.6)
                    Tone(d, step * beat * 0.5f, beat * 0.9f, scale[rng.Next(scale.Length)], 0.06f);
            return d;
        }

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        void Make(string id, float[] data)
        {
            var clip = AudioClip.Create(id, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clips[id] = clip;
        }

        /// <summary>Adds a note. freqEnd &gt; 0 glides the pitch; swell = soft rise and fall instead of a pluck.</summary>
        static void Tone(float[] d, float start, float duration, float freq, float amp,
            float freqEnd = -1f, float vibrato = 0f, bool swell = false)
        {
            int s0 = (int)(start * Rate), n = (int)(duration * Rate);
            float phase = 0f;
            for (int i = 0; i < n && s0 + i < d.Length; i++)
            {
                float t = i / (float)n;
                float f = (freqEnd > 0f ? Mathf.Lerp(freq, freqEnd, t) : freq) * (1f + 0.03f * Mathf.Sin(2f * Mathf.PI * vibrato * i / Rate));
                phase += 2f * Mathf.PI * f / Rate;
                float envelope = swell ? Mathf.Sin(t * Mathf.PI) : (1f - t) * (1f - t);
                d[s0 + i] = Mathf.Clamp(d[s0 + i] + amp * envelope * Mathf.Sin(phase), -1f, 1f);
            }
        }

        /// <summary>Adds smoothed white noise that fades out.</summary>
        static void Noise(float[] d, float start, float duration, float amp, float smooth)
        {
            int s0 = (int)(start * Rate), n = (int)(duration * Rate);
            float y = 0f;
            for (int i = 0; i < n && s0 + i < d.Length; i++)
            {
                float t = i / (float)n;
                y += smooth * (Random.Range(-1f, 1f) - y);
                d[s0 + i] = Mathf.Clamp(d[s0 + i] + amp * (1f - t) * (1f - t) * y * 2f, -1f, 1f);
            }
        }
    }
}
