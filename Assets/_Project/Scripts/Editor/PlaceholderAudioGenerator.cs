using System;
using System.IO;
using System.Text;
using ThePerfectLoser.Audio;
using UnityEditor;
using UnityEngine;

namespace ThePerfectLoser.EditorTools
{
    /// <summary>
    /// Generates clean, audible PCM16 .wav placeholder BGM and UI hover/click SFX
    /// under Assets/_Project/Audio/Placeholders/ and wires empty slots on DefaultAudioLibrary.
    /// </summary>
    public static class PlaceholderAudioGenerator
    {
        public const string AudioPlaceholderFolder = "Assets/_Project/Audio/Placeholders";
        public const string BgmPath = AudioPlaceholderFolder + "/Placeholder_MainMenuBGM.wav";
        public const string HoverSfxPath = AudioPlaceholderFolder + "/Placeholder_MenuHover.wav";
        public const string ClickSfxPath = AudioPlaceholderFolder + "/Placeholder_MenuClick.wav";

        public static void GenerateAndAssignPlaceholders(AudioLibrary library)
        {
            Directory.CreateDirectory(Path.GetFullPath(AudioPlaceholderFolder));

            if (!File.Exists(Path.GetFullPath(BgmPath)))
            {
                WriteWavFile(Path.GetFullPath(BgmPath), SynthesizeNoirMenuBgm(22050), 22050);
            }
            if (!File.Exists(Path.GetFullPath(HoverSfxPath)))
            {
                WriteWavFile(Path.GetFullPath(HoverSfxPath), SynthesizeHoverSfx(44100), 44100);
            }
            if (!File.Exists(Path.GetFullPath(ClickSfxPath)))
            {
                WriteWavFile(Path.GetFullPath(ClickSfxPath), SynthesizeClickSfx(44100), 44100);
            }

            AssetDatabase.ImportAsset(BgmPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(HoverSfxPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(ClickSfxPath, ImportAssetOptions.ForceUpdate);

            AudioClip bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmPath);
            AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>(HoverSfxPath);
            AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickSfxPath);

            if (library != null)
            {
                bool changed = false;
                if (library.MainMenuBGM == null && bgmClip != null)
                {
                    library.MainMenuBGM = bgmClip;
                    changed = true;
                }
                if (library.BattleBGM == null && bgmClip != null)
                {
                    library.BattleBGM = bgmClip;
                    changed = true;
                }
                if (library.CardHoverSFX == null && hoverClip != null)
                {
                    library.CardHoverSFX = hoverClip;
                    changed = true;
                }
                if (library.CardSelectSFX == null && clickClip != null)
                {
                    library.CardSelectSFX = clickClip;
                    changed = true;
                }

                if (changed)
                {
                    EditorUtility.SetDirty(library);
                }
            }
        }

        private static float[] SynthesizeNoirMenuBgm(int sampleRate)
        {
            // 16 beats at 100 BPM = 9.6 seconds exact seamless loop (Am7 -> Fmaj7 -> Dm7 -> E7)
            const float beatDuration = 0.6f;
            const int totalBeats = 16;
            int totalSamples = Mathf.RoundToInt(totalBeats * beatDuration * sampleRate);
            float[] samples = new float[totalSamples];

            float[] bassMidi =
            {
                45, 45, 52, 48, // Am
                41, 41, 48, 45, // F
                38, 38, 45, 41, // Dm
                40, 40, 47, 44  // E7
            };

            float[][] chordArps =
            {
                new float[] { 57, 60, 64, 67, 64, 60, 57, 64 }, // Am7
                new float[] { 53, 57, 60, 64, 60, 57, 53, 60 }, // Fmaj7
                new float[] { 50, 53, 57, 60, 57, 53, 50, 57 }, // Dm7
                new float[] { 52, 56, 59, 62, 59, 56, 52, 64 }  // E7
            };

            double bassPhase = 0.0;
            double arpPhase = 0.0;

            for (int i = 0; i < totalSamples; i++)
            {
                float time = (float)i / sampleRate;
                int beatIndex = Mathf.Min(totalBeats - 1, Mathf.FloorToInt(time / beatDuration));
                float beatLocal = (time - beatIndex * beatDuration) / beatDuration;

                // Warm walking bass
                float bassFreq = MidiToFreq(bassMidi[beatIndex]);
                float bassEnv = Mathf.Sin(Mathf.Clamp01(beatLocal / 0.06f) * Mathf.PI * 0.5f) * Mathf.Exp(-beatLocal * 2.6f);
                bassPhase += bassFreq / sampleRate;
                float bassWave = (float)(Math.Sin(bassPhase * Math.PI * 2.0) * 0.75 + Math.Sin(bassPhase * Math.PI * 4.0) * 0.25);

                // Soft electric-piano eighth-note arpeggio
                int barIndex = beatIndex / 4;
                int eighthInBar = Mathf.Min(7, Mathf.FloorToInt((time - barIndex * 4f * beatDuration) / (beatDuration * 0.5f)));
                float eighthStart = (barIndex * 8 + eighthInBar) * (beatDuration * 0.5f);
                float eighthLocal = Mathf.Max(0f, time - eighthStart);

                float arpFreq = MidiToFreq(chordArps[barIndex][eighthInBar]);
                float arpEnv = Mathf.Clamp01(eighthLocal / 0.012f) * Mathf.Exp(-eighthLocal * 6.5f);
                arpPhase += arpFreq / sampleRate;
                float arpWave = (float)(Math.Sin(arpPhase * Math.PI * 2.0) * 0.8 + Math.Sin(arpPhase * Math.PI * 6.0) * 0.15 * Math.Exp(-eighthLocal * 18f));

                float mix = bassWave * bassEnv * 0.24f + arpWave * arpEnv * 0.16f;

                // Tiny cross-fade on first/last 6ms so loop seam is click-free
                int fadeSamples = sampleRate * 6 / 1000;
                if (i < fadeSamples)
                {
                    mix *= (float)i / fadeSamples;
                }
                else if (i > totalSamples - fadeSamples)
                {
                    mix *= (float)(totalSamples - i) / fadeSamples;
                }

                samples[i] = Mathf.Clamp(mix, -0.95f, 0.95f);
            }

            return samples;
        }

        private static float[] SynthesizeHoverSfx(int sampleRate)
        {
            // Crisp wooden sign / card hover tick (~58 ms)
            int count = Mathf.RoundToInt(0.058f * sampleRate);
            float[] samples = new float[count];
            var rng = new System.Random(101);
            double phase = 0.0;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(740f, 390f, t);
                phase += freq / sampleRate;

                float env = Mathf.Exp(-t * 8.5f);
                float clickTransient = i < (sampleRate * 0.004f) ? ((float)rng.NextDouble() * 2f - 1f) * 0.28f : 0f;
                float body = (float)Math.Sin(phase * Math.PI * 2.0) * 0.45f;
                samples[i] = Mathf.Clamp((body + clickTransient) * env, -0.95f, 0.95f);
            }

            return samples;
        }

        private static float[] SynthesizeClickSfx(int sampleRate)
        {
            // Tactile two-tone wooden sign / poker chip confirm click (~135 ms)
            int count = Mathf.RoundToInt(0.135f * sampleRate);
            float[] samples = new float[count];
            double phase = 0.0;

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / sampleRate;
                bool secondNote = sec >= 0.042f;
                float localSec = secondNote ? (sec - 0.042f) : sec;

                float freq = secondNote ? 784f : 523.25f; // C5 -> G5 confirm fifth
                phase += freq / sampleRate;

                float attack = Mathf.Clamp01(localSec / 0.003f);
                float decay = Mathf.Exp(-localSec * (secondNote ? 24f : 34f));
                float tone = (float)(Math.Sin(phase * Math.PI * 2.0) * 0.75 + Math.Sin(phase * Math.PI * 4.0) * 0.25);

                samples[i] = Mathf.Clamp(tone * attack * decay * 0.52f, -0.95f, 0.95f);
            }

            return samples;
        }

        private static float MidiToFreq(float midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
        }

        private static void WriteWavFile(string fullPath, float[] samples, int sampleRate)
        {
            const short channels = 1;
            const short bitsPerSample = 16;
            int byteRate = sampleRate * channels * (bitsPerSample / 8);
            short blockAlign = (short)(channels * (bitsPerSample / 8));
            int dataSize = samples.Length * 2;

            using var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs, Encoding.ASCII);

            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataSize);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));

            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write(channels);
            bw.Write(sampleRate);
            bw.Write(byteRate);
            bw.Write(blockAlign);
            bw.Write(bitsPerSample);

            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataSize);

            for (int i = 0; i < samples.Length; i++)
            {
                short pcm = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                bw.Write(pcm);
            }
        }
    }
}
