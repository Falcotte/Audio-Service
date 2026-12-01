using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AngryKoala.Audio.Demo
{
    public static class DemoToneGenerator
    {
        private const string _outputFolder = "Assets/Demo/Audio";
        private const int _sampleRate = 44100;
        private const int _noiseSeed = 1234;

        [MenuItem("Angry Koala/Audio/Demo/Generate Tones")]
        private static void GenerateTones()
        {
            Directory.CreateDirectory(_outputFolder);

            WriteWave("Click", GenerateClick());
            WriteWave("Coin1", GenerateCoin(880f, 1318.5f));
            WriteWave("Coin2", GenerateCoin(988f, 1480f));
            WriteWave("Coin3", GenerateCoin(1108.7f, 1661.2f));
            WriteWave("Explosion", GenerateExplosion());
            WriteWave("Hum", GenerateHum());
            WriteWave("MusicA", GenerateMusic(new[] { 220f, 261.63f, 329.63f, 392f }, 16, 0.5f));
            WriteWave("MusicB", GenerateMusic(new[] { 293.66f, 369.99f, 440f, 554.37f, 440f, 369.99f }, 32, 0.25f));

            AssetDatabase.Refresh();
        }

        private static float[] GenerateClick()
        {
            var samples = new float[(int)(_sampleRate * 0.05f)];

            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / _sampleRate;
                float envelope = Mathf.Exp(-time * 70f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * 1200f * time) * envelope * 0.6f;
            }

            return samples;
        }

        private static float[] GenerateCoin(float firstFrequency, float secondFrequency)
        {
            var samples = new float[(int)(_sampleRate * 0.25f)];
            int switchIndex = (int)(_sampleRate * 0.07f);

            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / _sampleRate;
                bool second = i >= switchIndex;
                float noteTime = second ? (float)(i - switchIndex) / _sampleRate : time;
                float frequency = second ? secondFrequency : firstFrequency;
                float envelope = Mathf.Min(1f, noteTime * 400f) * Mathf.Exp(-noteTime * (second ? 14f : 40f));
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * noteTime) * envelope * 0.5f;
            }

            return samples;
        }

        private static float[] GenerateExplosion()
        {
            var samples = new float[(int)(_sampleRate * 0.7f)];
            var random = new System.Random(_noiseSeed);
            float lowPass = 0f;

            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / _sampleRate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                float smoothing = Mathf.Lerp(0.6f, 0.05f, Mathf.Clamp01(time / 0.5f));
                lowPass += (noise - lowPass) * smoothing;

                float envelope = Mathf.Min(1f, time * 1000f) * Mathf.Exp(-time * 6f);
                float thump = Mathf.Sin(2f * Mathf.PI * 55f * time) * Mathf.Exp(-time * 9f);
                samples[i] = (lowPass * 0.8f + thump * 0.5f) * envelope * 0.9f;
            }

            return samples;
        }

        private static float[] GenerateHum()
        {
            var samples = new float[_sampleRate];

            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / _sampleRate;
                float fundamental = Mathf.Sin(2f * Mathf.PI * 110f * time);
                float harmonic = Mathf.Sin(2f * Mathf.PI * 220f * time) * 0.4f;
                float wobble = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 2f * time);
                samples[i] = (fundamental + harmonic) * wobble * 0.35f;
            }

            return samples;
        }

        private static float[] GenerateMusic(float[] notes, int stepCount, float stepSeconds)
        {
            var samples = new float[(int)Math.Round(stepCount * stepSeconds * _sampleRate)];
            int stepSamples = (int)Math.Round(stepSeconds * _sampleRate);
            int tailSamples = (int)(_sampleRate * 1.2f);

            for (int step = 0; step < stepCount; step++)
            {
                float frequency = notes[step % notes.Length];

                if (step % (notes.Length * 2) >= notes.Length)
                {
                    frequency *= 2f;
                }

                int startIndex = step * stepSamples;

                for (int i = 0; i < tailSamples; i++)
                {
                    float time = (float)i / _sampleRate;
                    float envelope = Mathf.Min(1f, time * 100f) * Mathf.Exp(-time * 4f);
                    float sine = Mathf.Sin(2f * Mathf.PI * frequency * time);
                    float triangle = Mathf.Asin(Mathf.Sin(2f * Mathf.PI * frequency * 2f * time)) * (2f / Mathf.PI);
                    int index = (startIndex + i) % samples.Length;
                    samples[index] += (sine * 0.7f + triangle * 0.2f) * envelope * 0.25f;
                }
            }

            float peak = 0f;

            for (int i = 0; i < samples.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }

            if (peak > 0.8f)
            {
                float scale = 0.8f / peak;

                for (int i = 0; i < samples.Length; i++)
                {
                    samples[i] *= scale;
                }
            }

            return samples;
        }

        private static void WriteWave(string fileName, float[] samples)
        {
            string path = Path.Combine(_outputFolder, fileName + ".wav");
            int dataLength = samples.Length * 2;

            using var stream = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var writer = new BinaryWriter(stream);

            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + dataLength);
            writer.Write(new[] { 'W', 'A', 'V', 'E' });
            writer.Write(new[] { 'f', 'm', 't', ' ' });
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(_sampleRate);
            writer.Write(_sampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(dataLength);

            for (int i = 0; i < samples.Length; i++)
            {
                float clamped = Mathf.Clamp(samples[i], -1f, 1f);
                writer.Write((short)Mathf.RoundToInt(clamped * short.MaxValue));
            }
        }
    }
}
