using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.Audio.Tests
{
    public sealed class MusicPlaybackTests : AudioServiceTestBase
    {
        private const float _tolerance = 0.001f;
        private const float _crossfadeSeconds = 2f;

        [UnityTest]
        public IEnumerator PlayMusic_SetsCurrentMusicAndPlays()
        {
            AudioCue cue = CreateLoopingCue();

            AudioService.PlayMusic(cue);

            Assert.That(AudioService.CurrentMusic, Is.SameAs(cue));
            Assert.That(GetPlayingMusicSources().Count, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayMusic_SameCueAgain_DoesNotRestart()
        {
            AudioCue cue = CreateLoopingCue();
            AudioService.PlayMusic(cue, 0f);
            AudioSource source = GetPlayingMusicSources()[0];

            yield return new WaitForSecondsRealtime(0.3f);
            float timeBefore = source.time;

            AudioService.PlayMusic(cue, 0f);

            List<AudioSource> playing = GetPlayingMusicSources();
            Assert.That(playing.Count, Is.EqualTo(1));
            Assert.That(playing[0], Is.SameAs(source));
            Assert.That(source.time, Is.GreaterThanOrEqualTo(timeBefore));
            Assert.That(source.time, Is.GreaterThan(0.1f), "The music restarted.");

            yield return new WaitForSecondsRealtime(0.2f);

            Assert.That(source.time, Is.GreaterThan(timeBefore));
        }

        [UnityTest]
        public IEnumerator PlayMusic_Crossfade_FadesBetweenCues()
        {
            AudioCue first = CreateLoopingCue();
            AudioCue second = CreateLoopingCue();
            AudioService.PlayMusic(first, 0f);
            AudioSource firstSource = GetPlayingMusicSources()[0];
            float firstVolume = firstSource.volume;

            AudioService.PlayMusic(second, _crossfadeSeconds);

            Assert.That(AudioService.CurrentMusic, Is.SameAs(second));

            yield return new WaitForSecondsRealtime(0.2f);

            List<AudioSource> playing = GetPlayingMusicSources();
            Assert.That(playing.Count, Is.EqualTo(2));
            AudioSource secondSource = playing[0] == firstSource ? playing[1] : playing[0];
            float firstMidVolume = firstSource.volume;
            float secondMidVolume = secondSource.volume;
            Assert.That(firstMidVolume, Is.LessThan(firstVolume));
            Assert.That(secondMidVolume, Is.GreaterThan(0f));
            Assert.That(secondMidVolume, Is.LessThan(firstVolume));

            yield return new WaitForSecondsRealtime(0.2f);

            Assert.That(firstSource.volume, Is.LessThan(firstMidVolume));
            Assert.That(secondSource.volume, Is.GreaterThan(secondMidVolume));

            yield return WaitUntil(() => !firstSource.isPlaying, _crossfadeSeconds + 3f);

            Assert.That(firstSource.isPlaying, Is.False);
            Assert.That(secondSource.isPlaying, Is.True);
            Assert.That(secondSource.volume, Is.EqualTo(firstVolume).Within(_tolerance));
            Assert.That(AudioService.CurrentMusic, Is.SameAs(second));
        }

        [UnityTest]
        public IEnumerator PlayMusic_ZeroCrossfade_SwitchesAtOnce()
        {
            AudioCue first = CreateLoopingCue();
            AudioCue second = CreateLoopingCue();
            AudioService.PlayMusic(first, 0f);
            AudioSource firstSource = GetPlayingMusicSources()[0];

            AudioService.PlayMusic(second, 0f);

            List<AudioSource> playing = GetPlayingMusicSources();
            Assert.That(playing.Count, Is.EqualTo(1));
            Assert.That(playing[0], Is.Not.SameAs(firstSource));
            Assert.That(firstSource.isPlaying, Is.False);
            Assert.That(AudioService.CurrentMusic, Is.SameAs(second));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayMusic_QuickSwitches_EndsWithOnlyLastCue()
        {
            AudioCue first = CreateLoopingCue();
            AudioCue second = CreateLoopingCue();
            AudioCue third = CreateLoopingCue();

            AudioService.PlayMusic(first, _crossfadeSeconds);
            yield return null;
            AudioService.PlayMusic(second, _crossfadeSeconds);
            yield return null;
            AudioService.PlayMusic(third, _crossfadeSeconds);

            Assert.That(AudioService.CurrentMusic, Is.SameAs(third));

            yield return WaitUntil(() => GetPlayingMusicSources().Count == 1, _crossfadeSeconds + 3f);

            List<AudioSource> playing = GetPlayingMusicSources();
            Assert.That(playing.Count, Is.EqualTo(1));
            Assert.That(playing[0].clip, Is.SameAs(third.Clips[0]));
            Assert.That(AudioService.CurrentMusic, Is.SameAs(third));
        }

        [UnityTest]
        public IEnumerator PlayMusic_QuickSwitches_KeepFadingTheOutgoingTrack()
        {
            AudioCue first = CreateLoopingCue();
            AudioCue second = CreateLoopingCue();
            AudioCue third = CreateLoopingCue();

            AudioService.PlayMusic(first, 0f);
            AudioSource firstSource = GetPlayingMusicSources()[0];
            AudioService.PlayMusic(second, _crossfadeSeconds);
            yield return null;

            AudioService.PlayMusic(third, _crossfadeSeconds);

            Assert.That(firstSource.isPlaying, Is.True, "The loud outgoing track was cut instead of faded.");
            Assert.That(firstSource.clip, Is.SameAs(first.Clips[0]));
            Assert.That(firstSource.volume, Is.GreaterThan(0.5f));
            Assert.That(AudioService.CurrentMusic, Is.SameAs(third));
        }

        [UnityTest]
        public IEnumerator PlayMusic_BackToFadingCue_FadesItBackInWithoutRestart()
        {
            AudioCue first = CreateLoopingCue();
            AudioCue second = CreateLoopingCue();
            AudioService.PlayMusic(first, 0f);
            AudioSource firstSource = GetPlayingMusicSources()[0];

            yield return new WaitForSecondsRealtime(0.3f);

            AudioService.PlayMusic(second, _crossfadeSeconds);
            yield return new WaitForSecondsRealtime(0.2f);
            float timeBeforeReturn = firstSource.time;

            AudioService.PlayMusic(first, _crossfadeSeconds);

            Assert.That(AudioService.CurrentMusic, Is.SameAs(first));
            Assert.That(firstSource.isPlaying, Is.True);
            Assert.That(firstSource.time, Is.GreaterThanOrEqualTo(timeBeforeReturn), "The track restarted.");

            yield return WaitUntil(() => GetPlayingMusicSources().Count == 1, _crossfadeSeconds + 3f);

            List<AudioSource> playing = GetPlayingMusicSources();
            Assert.That(playing.Count, Is.EqualTo(1));
            Assert.That(playing[0], Is.SameAs(firstSource));
            Assert.That(AudioService.CurrentMusic, Is.SameAs(first));
        }

        [UnityTest]
        public IEnumerator PlayMusic_AfterStopMusic_FadesSameCueBackIn()
        {
            AudioCue cue = CreateLoopingCue();
            AudioService.PlayMusic(cue, 0f);
            AudioSource source = GetPlayingMusicSources()[0];

            AudioService.StopMusic(_crossfadeSeconds);
            yield return new WaitForSecondsRealtime(0.2f);

            AudioService.PlayMusic(cue, _crossfadeSeconds);

            Assert.That(AudioService.CurrentMusic, Is.SameAs(cue));

            yield return new WaitForSecondsRealtime(_crossfadeSeconds + 0.5f);

            List<AudioSource> playing = GetPlayingMusicSources();
            Assert.That(playing.Count, Is.EqualTo(1));
            Assert.That(playing[0], Is.SameAs(source));
            Assert.That(AudioService.CurrentMusic, Is.SameAs(cue));
        }

        [UnityTest]
        public IEnumerator StopMusic_ZeroFadeDuringCrossfade_StopsBothTracks()
        {
            AudioService.PlayMusic(CreateLoopingCue(), 0f);
            AudioService.PlayMusic(CreateLoopingCue(), _crossfadeSeconds);
            Assert.That(GetPlayingMusicSources().Count, Is.EqualTo(2));

            AudioService.StopMusic(0f);

            Assert.That(GetPlayingMusicSources().Count, Is.EqualTo(0));
            Assert.That(AudioService.CurrentMusic, Is.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StopMusic_ShortFadeDuringLongCrossfade_StopsBothTracksSoon()
        {
            AudioService.PlayMusic(CreateLoopingCue(), 0f);
            AudioService.PlayMusic(CreateLoopingCue(), 10f);

            AudioService.StopMusic(0.3f);

            yield return WaitUntil(() => GetPlayingMusicSources().Count == 0, 3f);

            Assert.That(GetPlayingMusicSources().Count, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator PlayMusic_CueDestroyedWhilePlaying_NextCueReplacesIt()
        {
            AudioCue first = CreateLoopingCue();
            AudioService.PlayMusic(first, 0f);
            AudioSource firstSource = GetPlayingMusicSources()[0];
            UnityEngine.Object.DestroyImmediate(first);

            AudioCue second = CreateLoopingCue();
            AudioService.PlayMusic(second, 0f);
            yield return null;

            List<AudioSource> playing = GetPlayingMusicSources();
            Assert.That(playing.Count, Is.EqualTo(1));
            Assert.That(playing[0], Is.Not.SameAs(firstSource));
            Assert.That(AudioService.CurrentMusic, Is.SameAs(second));
        }

        [UnityTest]
        public IEnumerator StopMusic_WithFade_ClearsCurrentMusicThenStops()
        {
            AudioService.PlayMusic(CreateLoopingCue(), 0f);
            AudioSource source = GetPlayingMusicSources()[0];
            float startVolume = source.volume;

            AudioService.StopMusic(_crossfadeSeconds);

            Assert.That(AudioService.CurrentMusic, Is.Null);

            yield return new WaitForSecondsRealtime(0.2f);

            Assert.That(source.isPlaying, Is.True);
            Assert.That(source.volume, Is.LessThan(startVolume));

            yield return WaitUntil(() => !source.isPlaying, _crossfadeSeconds + 3f);

            Assert.That(source.isPlaying, Is.False);
        }

        [UnityTest]
        public IEnumerator StopMusic_ZeroFade_StopsAtOnce()
        {
            AudioService.PlayMusic(CreateLoopingCue(), 0f);

            AudioService.StopMusic(0f);

            Assert.That(AudioService.CurrentMusic, Is.Null);
            Assert.That(GetPlayingMusicSources().Count, Is.EqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MusicVolume_FollowsMusicAndMasterChannels()
        {
            AudioService.PlayMusic(CreateLoopingCue(), 0f);
            AudioSource source = GetPlayingMusicSources()[0];
            float startVolume = source.volume;

            AudioService.SetVolume(AudioChannel.Music, 0.5f);
            Assert.That(source.volume, Is.EqualTo(startVolume * 0.5f).Within(_tolerance));

            AudioService.SetVolume(AudioChannel.Master, 0.5f);
            Assert.That(source.volume, Is.EqualTo(startVolume * 0.25f).Within(_tolerance));

            AudioService.SetMuted(AudioChannel.Music, true);
            Assert.That(source.volume, Is.EqualTo(0f).Within(_tolerance));

            AudioService.SetMuted(AudioChannel.Music, false);
            yield return null;
            Assert.That(source.volume, Is.EqualTo(startVolume * 0.25f).Within(_tolerance));
        }

        [UnityTest]
        public IEnumerator MusicVolume_IgnoresSfxChannel()
        {
            AudioService.PlayMusic(CreateLoopingCue(), 0f);
            AudioSource source = GetPlayingMusicSources()[0];
            float startVolume = source.volume;

            AudioService.SetVolume(AudioChannel.Sfx, 0.1f);
            AudioService.SetMuted(AudioChannel.Sfx, true);
            yield return null;

            Assert.That(source.volume, Is.EqualTo(startVolume).Within(_tolerance));
        }

        [UnityTest]
        public IEnumerator PlayMusic_SfxChannelCue_UsesMusicChannel()
        {
            AudioCue cue = CreateLoopingCue(configuredCue => configuredCue.Channel = AudioChannel.Sfx);
            AudioService.SetVolume(AudioChannel.Sfx, 0f);
            AudioService.SetVolume(AudioChannel.Music, 0.5f);

            AudioService.PlayMusic(cue, 0f);

            AudioSource source = GetPlayingMusicSources()[0];
            Assert.That(source.volume, Is.EqualTo(cue.Volume * 0.5f).Within(_tolerance));

            var data = new List<AudioVoiceData>();
            AudioService.GetData(data);
            Assert.That(data[0].Channel, Is.EqualTo(AudioChannel.Music));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayMusic_NonLoopingClipEnds_ClearsCurrentMusic()
        {
            AudioService.PlayMusic(CreateCue(_shortClipSeconds), 0f);
            Assert.That(AudioService.CurrentMusic, Is.Not.Null);

            yield return WaitUntil(() => AudioService.CurrentMusic == null);

            Assert.That(AudioService.CurrentMusic, Is.Null);
            Assert.That(GetPlayingMusicSources().Count, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator PlayMusic_NullCue_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => AudioService.PlayMusic(null));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayMusic_CueWithoutClips_WarnsAndKeepsCurrentMusic()
        {
            AudioCue current = CreateLoopingCue();
            AudioCue empty = CreateLoopingCue(configuredCue =>
            {
                configuredCue.name = "Empty Test Cue";
                configuredCue.SetClips(new List<AudioClip>());
            });
            AudioService.PlayMusic(current, 0f);
            LogAssert.Expect(LogType.Warning, new Regex("Empty Test Cue"));

            AudioService.PlayMusic(empty, 0f);

            Assert.That(AudioService.CurrentMusic, Is.SameAs(current));
            Assert.That(GetPlayingMusicSources().Count, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator GetData_IncludesMusic()
        {
            AudioCue cue = CreateLoopingCue();
            AudioService.Play(CreateLoopingCue());
            AudioService.PlayMusic(cue, 0f);

            var data = new List<AudioVoiceData>();
            AudioService.GetData(data);

            Assert.That(data.Count, Is.EqualTo(2));
            Assert.That(data[0].IsMusic, Is.False);
            Assert.That(data[1].IsMusic, Is.True);
            Assert.That(data[1].Channel, Is.EqualTo(AudioChannel.Music));
            Assert.That(data[1].Cue, Is.SameAs(cue));
            yield return null;
        }

        [UnityTest]
        public IEnumerator StopAll_LeavesMusicPlaying()
        {
            AudioCue cue = CreateLoopingCue();
            AudioService.PlayMusic(cue, 0f);
            AudioService.Play(CreateLoopingCue());

            AudioService.StopAll();

            Assert.That(AudioService.CurrentMusic, Is.SameAs(cue));
            Assert.That(GetPlayingMusicSources().Count, Is.EqualTo(1));
            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
            yield return null;
        }

        private List<AudioSource> GetPlayingMusicSources()
        {
            var playing = new List<AudioSource>();
            Transform musicTransform = AudioService.transform.Find("Music");

            foreach (AudioSource source in musicTransform.GetComponents<AudioSource>())
            {
                if (source.isPlaying)
                {
                    playing.Add(source);
                }
            }

            return playing;
        }
    }
}
