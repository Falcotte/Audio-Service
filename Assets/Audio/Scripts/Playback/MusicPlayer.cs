using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace AngryKoala.Audio
{
    internal sealed class MusicPlayer
    {
        private readonly Deck[] _decks = new Deck[2];

        private int _currentIndex;

        public AudioCue CurrentCue
        {
            get
            {
                Deck current = _decks[_currentIndex];
                return current.Cue != null && !current.StopWhenFaded ? current.Cue : null;
            }
        }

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
                _decks[i] = new Deck(source);
            }
        }

        public void Play(AudioCue cue, AudioClip clip, float volume, float pitch, AudioMixerGroup mixerGroup,
            float crossfadeSeconds, float outputVolume)
        {
            Deck current = _decks[_currentIndex];

            if (current.Cue == cue && !current.StopWhenFaded)
            {
                return;
            }

            if (current.Cue != null)
            {
                FadeOut(current, crossfadeSeconds);
            }

            _currentIndex = 1 - _currentIndex;
            Deck next = _decks[_currentIndex];

            if (next.Cue != null)
            {
                next.Clear();
            }

            AudioSource source = next.Source;
            source.clip = clip;
            source.loop = cue.Loop;
            source.pitch = pitch;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = cue.IgnorePause;
            source.outputAudioMixerGroup = mixerGroup;

            next.Cue = cue;
            next.BaseVolume = volume;
            next.StopWhenFaded = false;
            next.Fade.StartFade(0f, 0f);
            next.Fade.StartFade(1f, crossfadeSeconds);
            next.ApplyOutputVolume(outputVolume);
            source.Play();
        }

        public void Stop(float fadeSeconds)
        {
            Deck current = _decks[_currentIndex];

            if (current.Cue == null)
            {
                return;
            }

            FadeOut(current, fadeSeconds);
        }

        public void Update(float deltaTime, float outputVolume)
        {
            for (int i = 0; i < _decks.Length; i++)
            {
                Deck deck = _decks[i];

                if (deck.Cue == null)
                {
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
                if (_decks[i].Cue != null)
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

                if (deck.Cue == null)
                {
                    continue;
                }

                AudioSource source = deck.Source;
                results.Add(new AudioVoiceData(deck.Cue, source.clip, AudioChannel.Music, source.volume, source.time,
                    source.loop, true));
            }
        }

        private static void FadeOut(Deck deck, float fadeSeconds)
        {
            if (fadeSeconds <= 0f)
            {
                deck.Clear();
                return;
            }

            deck.Fade.StartFade(0f, fadeSeconds);
            deck.StopWhenFaded = true;
        }

        private sealed class Deck
        {
            public AudioSource Source { get; }
            public AudioCue Cue { get; set; }
            public float BaseVolume { get; set; }
            public VolumeFade Fade { get; } = new();
            public bool StopWhenFaded { get; set; }

            public Deck(AudioSource source)
            {
                Source = source;
            }

            public void ApplyOutputVolume(float outputVolume)
            {
                Source.volume = BaseVolume * Fade.Current * outputVolume;
            }

            public void Clear()
            {
                Source.Stop();
                Source.clip = null;
                Cue = null;
                StopWhenFaded = false;
                Fade.Reset();
            }
        }
    }
}
