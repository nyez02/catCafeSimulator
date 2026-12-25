using CatCafe.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace CatCafe.Audio
{
    public partial class AudioManager
    {
        private AudioClip ResolveMoodClip(string moodKey)
        {
            AudioClip target = moodKey switch
            {
                "night_gala" or "rush_hour" => nightGalaBgmClip != null ? nightGalaBgmClip : defaultBgmClip,
                "sakura_zen" or "tropical_beach" => sakuraBgmClip != null ? sakuraBgmClip : defaultBgmClip,
                _ => defaultBgmClip
            };

            if (target != null) return target;

            if (!cachedBranchBgm.TryGetValue(moodKey, out target) || target == null)
            {
                target = GenerateMoodBgmClip(moodKey);
                cachedBranchBgm[moodKey] = target;
            }
            return target;
        }

        private IEnumerator CrossfadeBgmRoutine(AudioClip nextClip)
        {
            const float halfFadeDuration = 0.35f;
            float startVol = bgmSource.volume;
            float elapsed = 0f;

            while (elapsed < halfFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                bgmSource.volume = Mathf.Lerp(startVol, 0f, elapsed / halfFadeDuration);
                yield return null;
            }

            bgmSource.clip = nextClip;
            bgmSource.loop = true;
            bgmSource.Play();

            elapsed = 0f;
            while (elapsed < halfFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                bgmSource.volume = Mathf.Lerp(0f, GetEffectiveBgmVolume(), elapsed / halfFadeDuration);
                yield return null;
            }

            bgmSource.volume = GetEffectiveBgmVolume();
            bgmFadeCoroutine = null;
        }

        // ============================================================
        // PROCEDURAL AUDIO FALLBACKS (Cached, Zero Alloc at Runtime)
        // ============================================================

        private static void ApplyWarmLowPass(float[] samples, int sampleRate, float cutoffHz)
        {
            float rc = 1f / (2f * Mathf.PI * cutoffHz);
            float dt = 1f / sampleRate;
            float alpha = dt / (rc + dt);
            float y = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                y += alpha * (samples[i] - y);
                samples[i] = y;
            }
        }

        private static AudioClip GenerateDoorbellClip()
        {
            const int sr = 44100;
            const float dur = 0.55f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float atk1 = Mathf.Clamp01(t / 0.01f);
                float s1 = t < 0.30f ? Mathf.Sin(2f * Mathf.PI * 659.25f * t) * Mathf.Exp(-6.5f * t) * atk1 : 0f; // E5 warm
                float t2 = t - 0.15f;
                float atk2 = t2 > 0f ? Mathf.Clamp01(t2 / 0.01f) : 0f;
                float s2 = t2 >= 0f ? Mathf.Sin(2f * Mathf.PI * 523.25f * t2) * Mathf.Exp(-5.5f * t2) * atk2 : 0f; // C5 warm
                samples[i] = (s1 + s2) * 0.24f;
            }
            ApplyWarmLowPass(samples, sr, 1600f);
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
                float hum = Mathf.Sin(2f * Mathf.PI * 115f * t) * 0.15f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur));
                samples[i] = (white * 0.12f + hum) * env;
            }
            ApplyWarmLowPass(samples, sr, 1100f);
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
                float freq = p < 0.38f ? Mathf.Lerp(410f, 680f, p / 0.38f) : Mathf.Lerp(680f, 360f, (p - 0.38f) / 0.62f);
                freq += Mathf.Sin(2f * Mathf.PI * 5.5f * t) * 12f;
                phase += 2f * Mathf.PI * freq / sr;
                float env = p < 0.15f ? (p / 0.15f) : (p < 0.72f ? 1f : (1f - (p - 0.72f) / 0.28f));
                samples[i] = (Mathf.Sin(phase) + Mathf.Sin(phase * 2f) * 0.22f) * env * 0.26f;
            }
            ApplyWarmLowPass(samples, sr, 2000f);
            AudioClip c = AudioClip.Create("ProcMeow", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateCoinChimeClip()
        {
            // Warm wooden marimba 2-note interval G4 -> D5 (no harsh 2kHz+ sine screech).
            const int sr = 44100;
            const float dur = 0.26f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float n1 = Mathf.Sin(2f * Mathf.PI * 392.00f * t) * Mathf.Exp(-14f * t) * Mathf.Clamp01(t / 0.006f);
                float t2 = t - 0.065f;
                float n2 = t2 >= 0f ? Mathf.Sin(2f * Mathf.PI * 587.33f * t2) * Mathf.Exp(-11f * t2) * Mathf.Clamp01(t2 / 0.006f) : 0f;
                samples[i] = (n1 * 0.22f + n2 * 0.26f);
            }
            ApplyWarmLowPass(samples, sr, 1800f);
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
            float[] notes = { 261.63f, 329.63f, 392.00f, 493.88f, 587.33f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float sum = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float lt = t - k * 0.085f;
                    if (lt < 0f) continue;
                    float env = Mathf.Exp(-5.5f * lt) * Mathf.Clamp01(lt / 0.008f);
                    sum += Mathf.Sin(2f * Mathf.PI * notes[k] * lt) * env * 0.14f;
                }
                samples[i] = sum;
            }
            ApplyWarmLowPass(samples, sr, 2000f);
            AudioClip c = AudioClip.Create("ProcChest", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateClickClip()
        {
            // Soft tactile wooden tap instead of a raw 620Hz sine beep.
            const int sr = 44100;
            const float dur = 0.042f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float freq = 320f * Mathf.Exp(-30f * t) + 145f;
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Exp(-72f * t) * Mathf.Clamp01(t / 0.002f);
                samples[i] = Mathf.Sin(phase) * env * 0.24f;
            }
            ApplyWarmLowPass(samples, sr, 1200f);
            AudioClip c = AudioClip.Create("ProcClick", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateLatteArtStrokeClip()
        {
            const int sr = 44100;
            const float dur = 0.15f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float n1 = Mathf.Sin(2f * Mathf.PI * 349.23f * t) * Mathf.Exp(-15f * t) * Mathf.Clamp01(t / 0.006f);
                float t2 = t - 0.045f;
                float n2 = t2 >= 0f ? Mathf.Sin(2f * Mathf.PI * 440.00f * t2) * Mathf.Exp(-16f * t2) * Mathf.Clamp01(t2 / 0.006f) : 0f;
                samples[i] = (n1 + n2) * 0.18f;
            }
            ApplyWarmLowPass(samples, sr, 1600f);
            AudioClip clip = AudioClip.Create("Proc_LatteStroke", count, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip GeneratePiggyBreakClip()
        {
            const int sr = 44100;
            const float dur = 0.48f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            float[] notes = { 392.00f, 493.88f, 587.33f, 659.25f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float sum = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float lt = t - (0.04f + k * 0.065f);
                    if (lt < 0f) continue;
                    float env = Mathf.Exp(-9f * lt) * Mathf.Clamp01(lt / 0.006f);
                    sum += Mathf.Sin(2f * Mathf.PI * notes[k] * lt) * env * 0.18f;
                }
                samples[i] = sum;
            }
            ApplyWarmLowPass(samples, sr, 1900f);
            AudioClip clip = AudioClip.Create("Proc_PiggyBreak", count, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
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
