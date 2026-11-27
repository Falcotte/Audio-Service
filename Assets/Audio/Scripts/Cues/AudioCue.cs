using System.Collections.Generic;
using UnityEngine;

namespace AngryKoala.Audio
{
    [CreateAssetMenu(menuName = "Angry Koala/Audio/Audio Cue", fileName = "AudioCue")]
    public sealed class AudioCue : ScriptableObject
    {
        [SerializeField] private List<AudioClip> _clips = new();
        public IReadOnlyList<AudioClip> Clips => _clips;

        [SerializeField] private AudioChannel _channel = AudioChannel.Sfx;
        public AudioChannel Channel
        {
            get => _channel;
            internal set => _channel = value;
        }

        [SerializeField] [Range(0f, 1f)] private float _volume = 1f;
        public float Volume
        {
            get => _volume;
            internal set => _volume = value;
        }

        [SerializeField] [Range(0f, 1f)] private float _volumeVariation;
        public float VolumeVariation
        {
            get => _volumeVariation;
            internal set => _volumeVariation = value;
        }

        [SerializeField] [Range(MinimumPitch, MaximumPitch)] private float _pitch = 1f;
        public float Pitch
        {
            get => _pitch;
            internal set => _pitch = value;
        }

        [SerializeField] [Range(0f, 1f)] private float _pitchVariation;
        public float PitchVariation
        {
            get => _pitchVariation;
            internal set => _pitchVariation = value;
        }

        [SerializeField] private bool _loop;
        public bool Loop
        {
            get => _loop;
            internal set => _loop = value;
        }

        [SerializeField] [Range(0f, 1f)] private float _spatialBlend;
        public float SpatialBlend
        {
            get => _spatialBlend;
            internal set => _spatialBlend = value;
        }

        [SerializeField] [Min(0f)] private float _minimumDistance = 1f;
        public float MinimumDistance
        {
            get => _minimumDistance;
            internal set => _minimumDistance = value;
        }

        [SerializeField] [Min(0f)] private float _maximumDistance = 50f;
        public float MaximumDistance
        {
            get => _maximumDistance;
            internal set => _maximumDistance = value;
        }

        [SerializeField] private bool _ignorePause;
        public bool IgnorePause
        {
            get => _ignorePause;
            internal set => _ignorePause = value;
        }

        [Tooltip("How many copies of this cue may play at once. When a new play goes over it, the oldest copy stops. 0 means no limit.")]
        [SerializeField] [Min(0)] private int _maximumInstances;
        public int MaximumInstances
        {
            get => _maximumInstances;
            internal set => _maximumInstances = value;
        }

        [Tooltip("Seconds that must pass between two plays of this cue. A play that comes sooner is dropped.")]
        [SerializeField] [Min(0f)] private float _minimumInterval;
        public float MinimumInterval
        {
            get => _minimumInterval;
            internal set => _minimumInterval = value;
        }

        internal const float MinimumPitch = 0.1f;
        internal const float MaximumPitch = 3f;

        private void OnValidate()
        {
            if (_maximumDistance < _minimumDistance)
            {
                _maximumDistance = _minimumDistance;
            }
        }

        internal void SetClips(IEnumerable<AudioClip> clips)
        {
            _clips.Clear();
            _clips.AddRange(clips);
        }
    }
}
