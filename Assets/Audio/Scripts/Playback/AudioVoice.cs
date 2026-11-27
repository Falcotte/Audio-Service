using AngryKoala.Pooling;
using UnityEngine;
using UnityEngine.Audio;

namespace AngryKoala.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioVoice : MonoBehaviour, IPoolable
    {
        internal AudioSource Source { get; private set; }
        internal AudioCue Cue { get; private set; }
        internal int PlayId { get; private set; }
        internal bool IsInUse { get; private set; }
        internal float BaseVolume { get; private set; }
        internal VolumeFade Fade { get; } = new();
        internal bool StopWhenFaded { get; set; }
        internal Transform FollowTarget { get; set; }

        private void Awake()
        {
            Source = GetComponent<AudioSource>();
        }

        public void OnRequestedFromPool()
        {
        }

        public void OnReturnedToPool()
        {
            if (Source != null)
            {
                Source.Stop();
                Source.clip = null;
            }

            Cue = null;
            FollowTarget = null;
            IsInUse = false;
            StopWhenFaded = false;
            Fade.Reset();
        }

        internal void Begin(AudioCue cue, AudioClip clip, float volume, float pitch, AudioMixerGroup mixerGroup,
            float channelOutputVolume)
        {
            if (Source == null)
            {
                Source = GetComponent<AudioSource>();
            }

            Cue = cue;
            PlayId++;
            IsInUse = true;
            BaseVolume = volume;
            StopWhenFaded = false;
            Fade.Reset();

            Source.playOnAwake = false;
            Source.clip = clip;
            Source.loop = cue.Loop;
            Source.pitch = pitch;
            Source.spatialBlend = cue.SpatialBlend;
            Source.minDistance = cue.MinimumDistance;
            Source.maxDistance = cue.MaximumDistance;
            Source.ignoreListenerPause = cue.IgnorePause;
            Source.outputAudioMixerGroup = mixerGroup;
            ApplyOutputVolume(channelOutputVolume);
            Source.Play();
        }

        internal void ApplyOutputVolume(float channelOutputVolume)
        {
            Source.volume = BaseVolume * Fade.Current * channelOutputVolume;
        }
    }
}
