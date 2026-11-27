using System.Collections.Generic;
using AngryKoala.Services;
using UnityEngine;

namespace AngryKoala.Audio
{
    public interface IAudioService : IService
    {
        AudioHandle Play(AudioCue cue);
        AudioHandle Play(AudioCue cue, Vector3 position);
        AudioHandle Play(AudioCue cue, Transform followTarget);
        bool IsPlaying(AudioHandle handle);
        void Stop(AudioHandle handle, float fadeSeconds = 0f);

        /// <summary>Stops every sound effect. Music keeps playing; stop it with StopMusic.</summary>
        void StopAll(float fadeSeconds = 0f);

        AudioCue CurrentMusic { get; }

        /// <summary>Music always plays on the Music channel, whatever the cue's channel; playing the cue that is already playing does nothing.</summary>
        void PlayMusic(AudioCue cue, float crossfadeSeconds = 1f);

        void StopMusic(float fadeSeconds = 1f);

        /// <summary>Pauses every sound effect and the music through AudioListener.pause, except cues marked Ignore Pause.</summary>
        void Pause();

        void Resume();

        float GetVolume(AudioChannel channel);
        void SetVolume(AudioChannel channel, float volume);
        bool IsMuted(AudioChannel channel);
        void SetMuted(AudioChannel channel, bool muted);

        void GetData(List<AudioVoiceData> results);
    }
}
