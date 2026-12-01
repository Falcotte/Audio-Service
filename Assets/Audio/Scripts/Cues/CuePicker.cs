using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace AngryKoala.Audio
{
    internal sealed class CuePicker
    {
        private readonly Random _random;
        private readonly Dictionary<AudioCue, int> _lastClipIndices = new();

        public CuePicker() : this(new Random())
        {
        }

        public CuePicker(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public AudioClip PickClip(AudioCue cue)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            int clipCount = cue.Clips.Count;

            if (clipCount == 0)
            {
                return null;
            }

            int index = PickClipIndex(cue, clipCount);
            _lastClipIndices[cue] = index;

            return cue.Clips[index];
        }

        public float PickVolume(AudioCue cue)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            return Mathf.Clamp01(cue.Volume + PickOffset(cue.VolumeVariation));
        }

        public float PickPitch(AudioCue cue)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            return Mathf.Clamp(cue.Pitch + PickOffset(cue.PitchVariation), AudioCue.MinimumPitch, AudioCue.MaximumPitch);
        }

        private int PickClipIndex(AudioCue cue, int clipCount)
        {
            if (clipCount == 1)
            {
                return 0;
            }

            if (!_lastClipIndices.TryGetValue(cue, out int lastIndex) || lastIndex >= clipCount)
            {
                return _random.Next(clipCount);
            }

            int index = _random.Next(clipCount - 1);
            return index >= lastIndex ? index + 1 : index;
        }

        private float PickOffset(float variation)
        {
            if (variation <= 0f)
            {
                return 0f;
            }

            return (float)(_random.NextDouble() * 2.0 - 1.0) * variation;
        }
    }
}
