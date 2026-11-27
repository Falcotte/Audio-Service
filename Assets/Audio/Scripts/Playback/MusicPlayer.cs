using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace AngryKoala.Audio
{
    internal sealed class MusicPlayer
    {
        public AudioCue CurrentCue
        {
            get
            {
                Deck current = _decks[_currentIndex];
                return current.IsActive && !current.StopWhenFaded ? current.Cue : null;
            }
        }

        private readonly Deck[] _decks = new Deck[2];

        private int _currentIndex;

        private const int _musicPriority = 0;

        public MusicPlayer(Transform parent)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var musicObject = new GameObject("Music");
            musicObject.transform.SetParent(parent, false);

            for (int i = 0; i < _decks.Length; i++)
            {
                var source = musicObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.priority = _musicPriority;
                _decks[i] = new Deck(source);
            }
        }

        public void Play(AudioCue cue, AudioClip clip, float volume, float pitch, AudioMixerGroup mixerGroup,
            float crossfadeSeconds, float outputVolume)
        {
            int fadingInIndex = FindDeckHolding(cue);

            for (int i = 0; i < _decks.Length; i++)
            {
                if (i != fadingInIndex && _decks[i].IsActive)
                {
                    FadeOut(_decks[i], crossfadeSeconds);
                }
            }

            if (fadingInIndex >= 0)
            {
                Deck returningDeck = _decks[fadingInIndex];
                returningDeck.StopWhenFaded = false;
                returningDeck.Fade.StartFade(1f, crossfadeSeconds);
                returningDeck.ApplyOutputVolume(outputVolume);
                _currentIndex = fadingInIndex;
                return;
            }

            _currentIndex = ChooseDeckForNewCue();
            Deck next = _decks[_currentIndex];

            if (next.IsActive)
            {
                next.Clear();
            }

            next.Begin(cue, clip, volume, pitch, mixerGroup);
            next.Fade.StartFade(0f, 0f);
            next.Fade.StartFade(1f, crossfadeSeconds);
            next.ApplyOutputVolume(outputVolume);
            next.Source.Play();
        }

        public void Stop(float fadeSeconds)
        {
            for (int i = 0; i < _decks.Length; i++)
            {
                if (_decks[i].IsActive)
                {
                    FadeOut(_decks[i], fadeSeconds);
                }
            }
        }

        public void Update(float deltaTime, float outputVolume)
        {
            for (int i = 0; i < _decks.Length; i++)
            {
                Deck deck = _decks[i];

                if (!deck.IsActive)
                {
                    continue;
                }

                if (AudioService.IsHeldByPause(deck.Source))
                {
                    deck.ApplyOutputVolume(outputVolume);
                    continue;
                }

                deck.Fade.Tick(deltaTime);

                if (deck.StopWhenFaded && deck.Fade.HasReachedTarget)
                {
                    deck.Clear();
                    continue;
                }

                if (!deck.Source.loop && !deck.Source.isPlaying)
                {
                    deck.Clear();
                    continue;
                }

                deck.ApplyOutputVolume(outputVolume);
            }
        }

        public void ApplyOutputVolume(float outputVolume)
        {
            for (int i = 0; i < _decks.Length; i++)
            {
                if (_decks[i].IsActive)
                {
                    _decks[i].ApplyOutputVolume(outputVolume);
                }
            }
        }

        public void AddData(List<AudioVoiceData> results)
        {
            for (int i = 0; i < _decks.Length; i++)
            {
                Deck deck = _decks[i];

                if (!deck.IsActive)
                {
                    continue;
                }

                AudioSource source = deck.Source;
                results.Add(new AudioVoiceData(deck.Cue, source.clip, AudioChannel.Music, source.volume, source.time,
                    source.loop, true));
            }
        }

        private int FindDeckHolding(AudioCue cue)
        {
            for (int i = 0; i < _decks.Length; i++)
            {
                if (_decks[i].IsActive && _decks[i].Cue == cue)
                {
                    return i;
                }
            }

            return -1;
        }

        private int ChooseDeckForNewCue()
        {
            int otherIndex = 1 - _currentIndex;

            if (!_decks[otherIndex].IsActive)
            {
                return otherIndex;
            }

            if (!_decks[_currentIndex].IsActive)
            {
                return _currentIndex;
            }

            return _decks[otherIndex].Fade.Current <= _decks[_currentIndex].Fade.Current ? otherIndex : _currentIndex;
        }

        private static void FadeOut(Deck deck, float fadeSeconds)
        {
            if (fadeSeconds <= 0f || AudioService.IsHeldByPause(deck.Source))
            {
                deck.Clear();
                return;
            }

            if (deck.StopWhenFaded && deck.Fade.RemainingSeconds <= fadeSeconds)
            {
                return;
            }

            deck.Fade.StartFade(0f, fadeSeconds);
            deck.StopWhenFaded = true;
        }

        private sealed class Deck
        {
            public AudioSource Source { get; }
            public AudioCue Cue { get; private set; }
            public bool IsActive { get; private set; }
            public VolumeFade Fade { get; } = new();
            public bool StopWhenFaded { get; set; }

            private float _baseVolume;

            public Deck(AudioSource source)
            {
                Source = source;
            }

            public void Begin(AudioCue cue, AudioClip clip, float volume, float pitch, AudioMixerGroup mixerGroup)
            {
                Cue = cue;
                IsActive = true;
                StopWhenFaded = false;
                _baseVolume = volume;

                Source.clip = clip;
                Source.loop = cue.Loop;
                Source.pitch = pitch;
                Source.spatialBlend = 0f;
                Source.ignoreListenerPause = cue.IgnorePause;
                Source.outputAudioMixerGroup = mixerGroup;
            }

            public void ApplyOutputVolume(float outputVolume)
            {
                Source.volume = _baseVolume * Fade.Current * outputVolume;
            }

            public void Clear()
            {
                Source.Stop();
                Source.clip = null;
                Cue = null;
                IsActive = false;
                StopWhenFaded = false;
                Fade.Reset();
            }
        }
    }
}
