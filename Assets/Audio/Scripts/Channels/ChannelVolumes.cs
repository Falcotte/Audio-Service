using System;
using UnityEngine;

namespace AngryKoala.Audio
{
    internal sealed class ChannelVolumes
    {
        private readonly float[] _volumes = { 1f, 1f, 1f };
        private readonly bool[] _muted = new bool[3];

        public float GetVolume(AudioChannel channel)
        {
            return _volumes[GetIndex(channel)];
        }

        public void SetVolume(AudioChannel channel, float volume)
        {
            _volumes[GetIndex(channel)] = Mathf.Clamp01(volume);
        }

        public bool IsMuted(AudioChannel channel)
        {
            return _muted[GetIndex(channel)];
        }

        public void SetMuted(AudioChannel channel, bool muted)
        {
            _muted[GetIndex(channel)] = muted;
        }

        public float GetOutputVolume(AudioChannel channel)
        {
            float masterVolume = GetAudibleVolume(AudioChannel.Master);

            return channel switch
            {
                AudioChannel.Master => masterVolume,
                AudioChannel.Music or AudioChannel.Sfx => masterVolume * GetAudibleVolume(channel),
                _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, null)
            };
        }

        private float GetAudibleVolume(AudioChannel channel)
        {
            int index = GetIndex(channel);
            return _muted[index] ? 0f : _volumes[index];
        }

        #region Utility

        private static int GetIndex(AudioChannel channel)
        {
            return channel switch
            {
                AudioChannel.Master => 0,
                AudioChannel.Music => 1,
                AudioChannel.Sfx => 2,
                _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, null)
            };
        }

        #endregion
    }
}
