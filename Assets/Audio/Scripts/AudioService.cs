using System;
using System.Collections.Generic;
using AngryKoala.Pooling;
using AngryKoala.Services;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace AngryKoala.Audio
{
    public sealed class AudioService : BaseService<IAudioService>, IAudioService
    {
        [SerializeField] private AudioVoice _voicePrefab;
        [SerializeField] [Min(1)] private int _maximumVoices = 32;
        [SerializeField] private AudioMixerGroup _masterMixerGroup;
        [SerializeField] private AudioMixerGroup _musicMixerGroup;
        [SerializeField] private AudioMixerGroup _sfxMixerGroup;

        public AudioCue CurrentMusic => _musicPlayer.CurrentCue;

        private readonly ChannelVolumes _channelVolumes = new();
        private readonly CuePicker _cuePicker = new();
        private readonly List<ActiveVoice> _activeVoices = new();
        private readonly Dictionary<AudioCue, float> _lastPlayTimes = new();

        private IPoolService _poolService;
        private MusicPlayer _musicPlayer;
        private bool _isPausedByService;

        protected override void Awake()
        {
            base.Awake();

            _musicPlayer = new MusicPlayer(transform);
        }

        private void Start()
        {
            EnsurePoolService();
        }

        public AudioHandle Play(AudioCue cue)
        {
            return PlayInternal(cue, transform.position, null);
        }

        public AudioHandle Play(AudioCue cue, Vector3 position)
        {
            return PlayInternal(cue, position, null);
        }

        public AudioHandle Play(AudioCue cue, Transform followTarget)
        {
            if (followTarget == null)
            {
                throw new ArgumentNullException(nameof(followTarget));
            }

            return PlayInternal(cue, followTarget.position, followTarget);
        }

        public bool IsPlaying(AudioHandle handle)
        {
            return handle.RefersToCurrentPlay;
        }

        public void Stop(AudioHandle handle, float fadeSeconds = 0f)
        {
            if (!handle.RefersToCurrentPlay)
            {
                return;
            }

            StopVoice(handle.Voice, fadeSeconds);
        }

        public void StopAll(float fadeSeconds = 0f)
        {
            for (int i = _activeVoices.Count - 1; i >= 0; i--)
            {
                if (i >= _activeVoices.Count)
                {
                    continue;
                }

                ActiveVoice activeVoice = _activeVoices[i];

                if (!IsCurrent(activeVoice))
                {
                    _activeVoices.RemoveAt(i);
                    continue;
                }

                StopVoice(activeVoice.Voice, fadeSeconds);
            }
        }

        public void PlayMusic(AudioCue cue, float crossfadeSeconds = 1f)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            if (cue == _musicPlayer.CurrentCue)
            {
                return;
            }

            AudioClip clip = _cuePicker.PickClip(cue);

            if (clip == null)
            {
                Debug.LogWarning($"Cannot play cue {cue.name}: it has no clips.", cue);
                return;
            }

            _musicPlayer.Play(cue, clip, _cuePicker.PickVolume(cue), _cuePicker.PickPitch(cue),
                GetMixerGroup(AudioChannel.Music), crossfadeSeconds,
                _channelVolumes.GetOutputVolume(AudioChannel.Music));
        }

        public void StopMusic(float fadeSeconds = 1f)
        {
            _musicPlayer.Stop(fadeSeconds);
        }

        public void Pause()
        {
            _isPausedByService = true;
            AudioListener.pause = true;
        }

        public void Resume()
        {
            _isPausedByService = false;
            AudioListener.pause = false;
        }

        public float GetVolume(AudioChannel channel)
        {
            return _channelVolumes.GetVolume(channel);
        }

        public void SetVolume(AudioChannel channel, float volume)
        {
            _channelVolumes.SetVolume(channel, volume);
            ApplyOutputVolumes();
        }

        public bool IsMuted(AudioChannel channel)
        {
            return _channelVolumes.IsMuted(channel);
        }

        public void SetMuted(AudioChannel channel, bool muted)
        {
            _channelVolumes.SetMuted(channel, muted);
            ApplyOutputVolumes();
        }

        public void GetData(List<AudioVoiceData> results)
        {
            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();

            for (int i = 0; i < _activeVoices.Count; i++)
            {
                ActiveVoice activeVoice = _activeVoices[i];

                if (!IsCurrent(activeVoice))
                {
                    continue;
                }

                AudioVoice voice = activeVoice.Voice;
                AudioSource source = voice.Source;
                results.Add(new AudioVoiceData(voice.Cue, source.clip, voice.Cue.Channel, source.volume, source.time,
                    source.loop, false));
            }

            _musicPlayer.AddData(results);
        }

        internal void Configure(AudioVoice voicePrefab, int maximumVoices)
        {
            _voicePrefab = voicePrefab;
            _maximumVoices = Mathf.Max(1, maximumVoices);
        }

        #region Internal Methods

        private AudioHandle PlayInternal(AudioCue cue, Vector3 position, Transform followTarget)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            if (_voicePrefab == null)
            {
                Debug.LogError("Cannot play a cue: the audio service has no voice prefab.", this);
                return AudioHandle.None;
            }

            if (cue.MinimumInterval > 0f && _lastPlayTimes.TryGetValue(cue, out float lastPlayTime) &&
                Time.unscaledTime - lastPlayTime < cue.MinimumInterval)
            {
                return AudioHandle.None;
            }

            AudioClip clip = _cuePicker.PickClip(cue);

            if (clip == null)
            {
                Debug.LogWarning($"Cannot play cue {cue.name}: it has no clips.", cue);
                return AudioHandle.None;
            }

            EnsurePoolService();
            PruneInvalidVoices();
            MakeRoom(cue);

            AudioVoice voice = _poolService.Get(_voicePrefab, position, Quaternion.identity, transform);

            if (voice == null)
            {
                return AudioHandle.None;
            }

            voice.Begin(cue, clip, _cuePicker.PickVolume(cue), _cuePicker.PickPitch(cue), GetMixerGroup(cue.Channel),
                _channelVolumes.GetOutputVolume(cue.Channel));
            voice.FollowTarget = followTarget;

            RemoveEntries(voice);
            _activeVoices.Add(new ActiveVoice(voice, voice.PlayId));
            _lastPlayTimes[cue] = Time.unscaledTime;

            return new AudioHandle(voice, voice.PlayId);
        }

        #endregion

        private void EnsurePoolService()
        {
            if (_poolService is Object poolServiceObject && poolServiceObject != null)
            {
                return;
            }

            _poolService = ServiceLocator.Get<IPoolService>();
        }

        private void MakeRoom(AudioCue cue)
        {
            if (cue.MaximumInstances > 0)
            {
                while (CountCopies(cue) >= cue.MaximumInstances)
                {
                    ReleaseOldestCopy(cue);
                }
            }

            while (_activeVoices.Count >= _maximumVoices)
            {
                ReleaseAt(0);
            }
        }

        private int CountCopies(AudioCue cue)
        {
            int count = 0;

            for (int i = 0; i < _activeVoices.Count; i++)
            {
                if (_activeVoices[i].Voice.Cue == cue)
                {
                    count++;
                }
            }

            return count;
        }

        private void ReleaseOldestCopy(AudioCue cue)
        {
            for (int i = 0; i < _activeVoices.Count; i++)
            {
                if (_activeVoices[i].Voice.Cue == cue)
                {
                    ReleaseAt(i);
                    return;
                }
            }
        }

        private void StopVoice(AudioVoice voice, float fadeSeconds)
        {
            if (fadeSeconds <= 0f || IsHeldByPause(voice.Source))
            {
                RemoveEntries(voice);
                _poolService.Return(voice);
                return;
            }

            voice.Fade.StartFade(0f, fadeSeconds);
            voice.StopWhenFaded = true;
        }

        private void ReleaseAt(int index)
        {
            AudioVoice voice = _activeVoices[index].Voice;
            _activeVoices.RemoveAt(index);
            _poolService.Return(voice);
        }

        private void RemoveEntries(AudioVoice voice)
        {
            for (int i = _activeVoices.Count - 1; i >= 0; i--)
            {
                if (_activeVoices[i].Voice == voice)
                {
                    _activeVoices.RemoveAt(i);
                }
            }
        }

        private void PruneInvalidVoices()
        {
            for (int i = _activeVoices.Count - 1; i >= 0; i--)
            {
                if (!IsCurrent(_activeVoices[i]))
                {
                    _activeVoices.RemoveAt(i);
                }
            }
        }

        private void ApplyOutputVolumes()
        {
            _musicPlayer.ApplyOutputVolume(_channelVolumes.GetOutputVolume(AudioChannel.Music));

            for (int i = 0; i < _activeVoices.Count; i++)
            {
                ActiveVoice activeVoice = _activeVoices[i];

                if (IsCurrent(activeVoice))
                {
                    ApplyOutputVolume(activeVoice.Voice);
                }
            }
        }

        private void ApplyOutputVolume(AudioVoice voice)
        {
            voice.ApplyOutputVolume(_channelVolumes.GetOutputVolume(voice.Cue.Channel));
        }

        private AudioMixerGroup GetMixerGroup(AudioChannel channel)
        {
            if (channel == AudioChannel.Sfx && _sfxMixerGroup != null)
            {
                return _sfxMixerGroup;
            }

            if (channel == AudioChannel.Music && _musicMixerGroup != null)
            {
                return _musicMixerGroup;
            }

            return _masterMixerGroup;
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;

            _musicPlayer.Update(deltaTime, _channelVolumes.GetOutputVolume(AudioChannel.Music));

            for (int i = _activeVoices.Count - 1; i >= 0; i--)
            {
                if (i >= _activeVoices.Count)
                {
                    continue;
                }

                ActiveVoice activeVoice = _activeVoices[i];

                if (!IsCurrent(activeVoice))
                {
                    _activeVoices.RemoveAt(i);
                    continue;
                }

                AudioVoice voice = activeVoice.Voice;

                if (IsHeldByPause(voice.Source))
                {
                    ApplyOutputVolume(voice);
                    continue;
                }

                voice.Fade.Tick(deltaTime);

                if (voice.StopWhenFaded && voice.Fade.HasReachedTarget)
                {
                    ReleaseAt(i);
                    continue;
                }

                if (!voice.Source.loop && !voice.Source.isPlaying)
                {
                    ReleaseAt(i);
                    continue;
                }

                ApplyOutputVolume(voice);
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _activeVoices.Count; i++)
            {
                ActiveVoice activeVoice = _activeVoices[i];

                if (!IsCurrent(activeVoice))
                {
                    continue;
                }

                AudioVoice voice = activeVoice.Voice;
                Transform followTarget = voice.FollowTarget;

                if (ReferenceEquals(followTarget, null))
                {
                    continue;
                }

                if (followTarget == null)
                {
                    voice.FollowTarget = null;
                    continue;
                }

                voice.transform.position = followTarget.position;
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            if (_isPausedByService)
            {
                Resume();
            }

            _activeVoices.Clear();
            _lastPlayTimes.Clear();
        }

        private readonly struct ActiveVoice
        {
            public AudioVoice Voice { get; }
            public int PlayId { get; }

            public ActiveVoice(AudioVoice voice, int playId)
            {
                Voice = voice;
                PlayId = playId;
            }
        }

        #region Utility

        private static bool IsCurrent(ActiveVoice activeVoice)
        {
            AudioVoice voice = activeVoice.Voice;
            return voice != null && voice.IsInUse && voice.PlayId == activeVoice.PlayId;
        }

        internal static bool IsHeldByPause(AudioSource source)
        {
            return AudioListener.pause && !source.ignoreListenerPause;
        }

        #endregion
    }
}
