using CatCafe.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace CatCafe.Audio
{
    public partial class AudioManager
    {
        // ============================================================
        // PROCEDURAL AUDIO FALLBACKS (Cached, Zero Alloc at Runtime)
        // ============================================================

        private static AudioClip GenerateDoorbellClip()
        {
            const int sr = 44100;
            const float dur = 0.55f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float s1 = t < 0.24f ? Mathf.Sin(2f * Mathf.PI * 1046.50f * t) * Mathf.Exp(-7f * t) : 0f; // C6
                float s2 = t >= 0.16f ? Mathf.Sin(2f * Mathf.PI * 1318.51f * (t - 0.16f)) * Mathf.Exp(-6f * (t - 0.16f)) : 0f; // E6
                samples[i] = (s1 + s2) * 0.28f;
            }
            AudioClip c = AudioClip.Create("ProcDoorbell", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateCoffeeMachineClip()
        {
            const int sr = 44100;
            const float dur = 0.65f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            uint seed = 2463534242u;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                seed ^= seed << 13;
                seed ^= seed >> 17;
                seed ^= seed << 5;
                float white = ((seed & 0xFFFF) / 32768f) - 1f;
                float hum = Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.18f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur));
                samples[i] = (white * 0.14f + hum) * env;
            }
            AudioClip c = AudioClip.Create("ProcCoffeeBrew", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateCatMeowClip()
        {
            const int sr = 44100;
            const float dur = 0.52f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float p = t / dur;
                float freq = p < 0.38f ? Mathf.Lerp(430f, 780f, p / 0.38f) : Mathf.Lerp(780f, 390f, (p - 0.38f) / 0.62f);
                freq += Mathf.Sin(2f * Mathf.PI * 6f * t) * 14f;
                phase += 2f * Mathf.PI * freq / sr;
                float env = p < 0.15f ? (p / 0.15f) : (p < 0.72f ? 1f : (1f - (p - 0.72f) / 0.28f));
                samples[i] = (Mathf.Sin(phase) + Mathf.Sin(phase * 2f) * 0.32f) * env * 0.30f;
            }
            AudioClip c = AudioClip.Create("ProcMeow", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateCoinChimeClip()
        {
            const int sr = 44100;
            const float dur = 0.38f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-7.5f * t);
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 1975.53f * t) + Mathf.Sin(2f * Mathf.PI * 2637.02f * t) * 0.7f) * env * 0.24f;
            }
            AudioClip c = AudioClip.Create("ProcCoin", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateChestOpenClip()
        {
            const int sr = 44100;
            const float dur = 0.70f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                int nIdx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / 0.12f));
                float localT = t - nIdx * 0.12f;
                float env = Mathf.Exp(-5.5f * localT);
                samples[i] = (Mathf.Sin(2f * Mathf.PI * notes[nIdx] * t) + Mathf.Sin(2f * Mathf.PI * notes[nIdx] * 2f * t) * 0.25f) * env * 0.26f;
            }
            AudioClip c = AudioClip.Create("ProcChest", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateClickClip()
        {
            const int sr = 44100;
            const float dur = 0.045f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float env = 1f - (float)i / count;
                samples[i] = Mathf.Sin(2f * Mathf.PI * 620f * t) * env * 0.22f;
            }
            AudioClip c = AudioClip.Create("ProcClick", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateMoodBgmClip(string moodKey)
        {
            const int sr = 22050;
            float chordDur = moodKey == "night_gala"? 1.25f : 2.5f;
            float totalDur = chordDur * 4f;
            int count = (int)(sr * totalDur);
            float[] samples = new float[count];

            float[][] chords = moodKey switch
            {
                "sakura_zen"=> new[]
                {
                    new[] { 293.66f, 349.23f, 440.00f, 523.25f }, // Pentatonic zen
                    new[] { 261.63f, 329.63f, 392.00f, 523.25f },
                    new[] { 220.00f, 293.66f, 349.23f, 440.00f },
                    new[] { 196.00f, 293.66f, 392.00f, 440.00f }
                },
                "tropical_beach"=> new[]
                {
                    new[] { 261.63f, 329.63f, 392.00f, 440.00f },
                    new[] { 349.23f, 440.00f, 523.25f, 587.33f },
                    new[] { 293.66f, 392.00f, 493.88f, 587.33f },
                    new[] { 261.63f, 329.63f, 392.00f, 523.25f }
                },
                "royal_patisserie"=> new[]
                {
                    new[] { 261.63f, 329.63f, 392.00f, 493.88f },
                    new[] { 246.94f, 293.66f, 392.00f, 493.88f },
                    new[] { 220.00f, 261.63f, 329.63f, 440.00f },
                    new[] { 196.00f, 246.94f, 293.66f, 392.00f }
                },
                "skyline_penthouse"=> new[]
                {
                    new[] { 220.00f, 261.63f, 329.63f, 415.30f },
                    new[] { 196.00f, 246.94f, 293.66f, 392.00f },
                    new[] { 174.61f, 220.00f, 261.63f, 349.23f },
                    new[] { 164.81f, 207.65f, 246.94f, 329.63f }
                },
                "night_gala"=> new[]
                {
                    new[] { 293.66f, 369.99f, 440.00f, 587.33f },
                    new[] { 329.63f, 415.30f, 493.88f, 659.25f },
                    new[] { 349.23f, 440.00f, 523.25f, 698.46f },
                    new[] { 392.00f, 493.88f, 587.33f, 783.99f }
                },
                _ => new[]
                {
                    new[] { 261.63f, 329.63f, 392.00f, 493.88f },
                    new[] { 220.00f, 261.63f, 329.63f, 392.00f },
                    new[] { 293.66f, 349.23f, 440.00f, 523.25f },
                    new[] { 196.00f, 246.94f, 293.66f, 349.23f }
                }
            };

            float pulseFreq = moodKey == "night_gala"? 3.2f : 1.0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                int cIdx = Mathf.FloorToInt(t / chordDur) % 4;
                float cTime = t % chordDur;
                float cProg = cTime / chordDur;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(cProg));
                float pulse = moodKey == "night_gala"? (0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * pulseFreq * t)) : 1f;

                float sum = 0f;
                float[] chord = chords[cIdx];
                for (int n = 0; n < chord.Length; n++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * chord[n] * cTime) * 0.045f;
                }
                samples[i] = sum * env * pulse;
            }

            AudioClip clip = AudioClip.Create($"ProcBGM_{moodKey}", count, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
