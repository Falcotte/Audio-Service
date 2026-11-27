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
        void StopAll(float fadeSeconds = 0f);

        float GetVolume(AudioChannel channel);
        void SetVolume(AudioChannel channel, float volume);
        bool IsMuted(AudioChannel channel);
        void SetMuted(AudioChannel channel, bool muted);

        void GetData(List<AudioVoiceData> results);
    }
}
