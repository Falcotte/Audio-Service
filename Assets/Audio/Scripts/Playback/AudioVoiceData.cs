using UnityEngine;

namespace AngryKoala.Audio
{
    public readonly struct AudioVoiceData
    {
        public AudioCue Cue { get; }
        public AudioClip Clip { get; }
        public AudioChannel Channel { get; }
        public float Volume { get; }
        public float Time { get; }
        public bool IsLooping { get; }
        public bool IsMusic { get; }

        internal AudioVoiceData(AudioCue cue, AudioClip clip, AudioChannel channel, float volume, float time,
            bool isLooping, bool isMusic)
        {
            Cue = cue;
            Clip = clip;
            Channel = channel;
            Volume = volume;
            Time = time;
            IsLooping = isLooping;
            IsMusic = isMusic;
        }
    }
}
