using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Synthesises the placeholder SFX and music loop as WAV files, so no third-party audio is needed.
    /// Output is deterministic: unchanged sounds are not rewritten.
    /// </summary>
    public static class ShadowStrikeAudioBuilder
    {
        public const string AudioRoot = "Assets/_Game/Audio";
        private const int SampleRate = 22050;

        public static AudioClip Kill() => Build("sfx_kill.wav", 0.18f, (t, p, rng) =>
            (Noise(rng) * 0.55f + Sine(900f - 2600f * t, t) * 0.35f) * Decay(p, 3f));

        public static AudioClip Hit() => Build("sfx_hit.wav", 0.25f, (t, p, rng) =>
            (Sine(150f - 180f * t, t) * 0.8f + Noise(rng) * 0.2f) * Decay(p, 2f));

        public static AudioClip Win() => Build("sfx_win.wav", 0.7f, (t, p, rng) =>
            Sine(Note(t, 0.14f, 523.25f, 659.25f, 783.99f, 1046.5f), t) * 0.5f * Decay(p, 1f));

        public static AudioClip Fail() => Build("sfx_fail.wav", 0.6f, (t, p, rng) =>
            Sine(Note(t, 0.18f, 330f, 262f, 196f), t) * 0.55f * Decay(p, 1f));

        public static AudioClip Spotted() => Build("sfx_spotted.wav", 0.22f, (t, p, rng) =>
            Sine(Note(t, 0.08f, 880f, 1320f), t) * 0.45f * Decay(p, 1.5f));

        public static AudioClip Heal() => Build("sfx_heal.wav", 0.35f, (t, p, rng) =>
            Sine(Note(t, 0.1f, 660f, 880f, 1100f), t) * 0.4f * Decay(p, 1.2f));

        // A short glassy blip; the game raises its pitch for each orb in a row.
        public static AudioClip Orb() => Build("sfx_orb.wav", 0.16f, (t, p, rng) =>
            (Sine(740f, t) * 0.5f + Sine(1480f, t) * 0.25f + Sine(2220f, t) * 0.1f) * Decay(p, 2.5f));

        // A sealed gate giving way: a heavy thud under a bright shatter.
        public static AudioClip Gate() => Build("sfx_gate.wav", 0.8f, (t, p, rng) =>
            (Sine(92f - 50f * t, t) * 0.75f * Mathf.Exp(-t * 7f) + Noise(rng) * 0.4f * Mathf.Exp(-t * 18f)
             + (Sine(1175f, t) + Sine(1568f, t) * 0.7f + Sine(2349f, t) * 0.4f) * 0.13f * Mathf.Exp(-t * 4.5f)) * Decay(p, 0.6f));

        // A dash: a breath of air that rises and is gone.
        public static AudioClip Dash()
        {
            float soft = 0f;
            return Build("sfx_dash.wav", 0.26f, (t, p, rng) =>
            {
                soft += (Noise(rng) - soft) * Mathf.Lerp(0.08f, 0.5f, p);
                return soft * 1.5f * Mathf.Sin(p * Mathf.PI) * (1f - 0.5f * p);
            });
        }

        // Lightning jumping across: a dry crackle over a buzz.
        public static AudioClip Zap() => Build("sfx_zap.wav", 0.2f, (t, p, rng) =>
            (Noise(rng) * (rng.NextDouble() < 0.35 ? 0.8f : 0.12f) + Mathf.Sign(Sine(130f, t)) * 0.12f) * Decay(p, 2.2f));

        // A hand of cards laid down: three soft flicks.
        public static AudioClip Cards()
        {
            float soft = 0f;
            return Build("sfx_cards.wav", 0.34f, (t, p, rng) =>
            {
                soft += (Noise(rng) - soft) * 0.45f;
                float since = t % 0.09f;
                return t < 0.27f ? soft * Mathf.Exp(-since * 70f) * 0.9f : 0f;
            });
        }

        // A hand with something special in it: a shimmer over the flicks.
        public static AudioClip Epic() => Build("sfx_epic.wav", 0.9f, (t, p, rng) =>
        {
            float note = Note(t, 0.09f, 587f, 740f, 880f, 1175f);
            return (Sine(note, t) * 0.3f + Sine(note * 2.01f, t) * 0.12f + Sine(note * 3f, t) * 0.05f + Noise(rng) * 0.03f) * Decay(p, 1.1f);
        });

        // A prize taken: four quick rising bells.
        public static AudioClip Prize() => Build("sfx_prize.wav", 0.6f, (t, p, rng) =>
        {
            float note = Note(t, 0.075f, 784f, 988f, 1175f, 1568f);
            return (Sine(note, t) * 0.38f + Sine(note * 2f, t) * 0.12f) * Decay(p, 1.4f);
        });

        public static AudioClip Bell() => Build("sfx_bell.wav", 1.2f, (t, p, rng) =>
        {
            float ring = Mathf.Sin(t * 2f * Mathf.PI * 523f) + 0.6f * Mathf.Sin(t * 2f * Mathf.PI * 1244f) + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * 1888f);
            return ring * 0.28f * Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t * 200f);
        });

        // Two short low notes: something is about to land.
        public static AudioClip Warning() => Build("sfx_warning.wav", 0.24f, (t, p, rng) =>
        {
            float note = t < 0.12f ? 330f : 262f;
            float local = t < 0.12f ? t : t - 0.12f;
            return Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * note)) * 0.16f * Mathf.Exp(-local * 18f);
        });

        public static AudioClip Victory() => Build("sfx_victory.wav", 1.1f, (t, p, rng) =>
        {
            float note = Note(t, 0.16f, 392f, 523f, 659f, 784f);
            float tone = Mathf.Sin(t * 2f * Mathf.PI * note) + 0.4f * Mathf.Sin(t * 4f * Mathf.PI * note);
            return tone * 0.26f * Mathf.Clamp01((1.1f - t) * 3f);
        });

        public static AudioClip Thunder()
        {
            float low = 0f, rumble = 0f;
            return Build("sfx_thunder.wav", 1.6f, (t, p, rng) =>
            {
                float noise = Noise(rng);
                low += (noise - low) * 0.18f;
                rumble += (noise - rumble) * 0.02f;
                float crack = low * Mathf.Exp(-t * 9f) * 1.6f;
                float roll = rumble * 5f * (0.6f + 0.4f * Sine(3.1f, t)) * Decay(p, 1.4f);
                return crack + roll;
            });
        }

        // Filtered noise that swells and falls; the last second fades into the first so the loop has no seam.
        public static AudioClip Wind()
        {
            const float Seconds = 6f, Blend = 1f;
            int count = Mathf.RoundToInt(Seconds * SampleRate), tail = Mathf.RoundToInt(Blend * SampleRate);
            var noise = new float[count + tail];
            var rng = new System.Random(77);
            float soft = 0f, softer = 0f;
            for (int i = 0; i < noise.Length; i++)
            {
                float t = (float)i / SampleRate;
                soft += (Noise(rng) - soft) * (0.05f + 0.03f * Sine(1f / Seconds * 2f, t));
                softer += (soft - softer) * 0.25f;
                noise[i] = softer * 3.2f * (0.7f + 0.3f * Sine(1f / Seconds * 3f, t));
            }
            for (int i = 0; i < tail; i++)
            {
                float mix = (float)i / tail;
                noise[i] = noise[i] * mix + noise[count + i] * (1f - mix);
            }
            int at = 0;
            return Build("sfx_wind.wav", Seconds, (t, p, unused) => noise[Mathf.Min(count - 1, at++)]);
        }

        // 8 s loop: low drone, a soft pulse twice a second and a sparse minor motif.
        public static AudioClip Music() => Build("music_loop.wav", 8f, (t, p, rng) =>
        {
            float beat = t % 0.5f;
            float pulse = Sine(55f, beat) * Mathf.Exp(-beat * 14f) * 0.45f;
            float drone = (Sine(110f, t) + Sine(164.75f, t) * 0.6f) * 0.07f;
            float step = t % 1f;
            float motif = Sine(Note(t, 1f, 440f, 0f, 523.25f, 0f, 392f, 0f, 329.63f, 0f), step)
                          * Mathf.Exp(-step * 4f) * 0.10f;
            return pulse + drone + motif;
        });

        private static float Sine(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);
        private static float Noise(System.Random rng) => (float)rng.NextDouble() * 2f - 1f;
        private static float Decay(float progress, float power) => Mathf.Pow(1f - progress, power);

        private static float Note(float t, float noteLength, params float[] notes)
        {
            return notes[Mathf.Min(notes.Length - 1, (int)(t / noteLength))];
        }

        private static AudioClip Build(string fileName, float seconds, Func<float, float, System.Random, float> sample)
        {
            if (!AssetDatabase.IsValidFolder(AudioRoot))
            {
                Directory.CreateDirectory(AudioRoot);
                AssetDatabase.Refresh();
            }

            int count = Mathf.RoundToInt(seconds * SampleRate);
            var rng = new System.Random(1234);
            byte[] data;

            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write("RIFF".ToCharArray());
                writer.Write(36 + count * 2);
                writer.Write("WAVEfmt ".ToCharArray());
                writer.Write(16);
                writer.Write((short)1);       // PCM
                writer.Write((short)1);       // mono
                writer.Write(SampleRate);
                writer.Write(SampleRate * 2); // bytes per second
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write("data".ToCharArray());
                writer.Write(count * 2);

                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / SampleRate;
                    float fadeIn = Mathf.Clamp01(t / 0.005f); // avoids a click at the start
                    float value = Mathf.Clamp(sample(t, (float)i / count, rng) * fadeIn, -1f, 1f);
                    writer.Write((short)(value * short.MaxValue));
                }

                writer.Flush();
                data = stream.ToArray();
            }

            string path = $"{AudioRoot}/{fileName}";
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(data))
            {
                File.WriteAllBytes(path, data);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
