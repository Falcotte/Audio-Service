using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.Audio.Tests
{
    public sealed class PauseTests : AudioServiceTestBase
    {
        private const float _fadeSeconds = 2f;

        [UnityTest]
        public IEnumerator Pause_PausesListenerAndResumeUnpausesIt()
        {
            AudioService.Pause();

            Assert.That(AudioListener.pause, Is.True);

            AudioService.Resume();

            Assert.That(AudioListener.pause, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pause_OneShotPausedPastItsLength_IsKeptAndFinishesAfterResume()
        {
            AudioHandle handle = AudioService.Play(CreateCue(_shortClipSeconds));

            AudioService.Pause();
            yield return new WaitForSecondsRealtime(_shortClipSeconds * 3f);

            Assert.That(AudioService.IsPlaying(handle), Is.True, "A paused one-shot was released as finished.");
            Assert.That(GetVoicesInUse(), Is.EqualTo(1));

            AudioService.Resume();
            yield return WaitUntil(() => !AudioService.IsPlaying(handle));

            Assert.That(AudioService.IsPlaying(handle), Is.False);
            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Pause_OneShotStartedWhilePaused_PlaysAfterResume()
        {
            AudioService.Pause();
            AudioHandle handle = AudioService.Play(CreateCue(_longClipSeconds));

            yield return new WaitForSecondsRealtime(0.3f);

            Assert.That(AudioService.IsPlaying(handle), Is.True);

            AudioService.Resume();
            yield return new WaitForSecondsRealtime(0.3f);

            Assert.That(AudioService.IsPlaying(handle), Is.True);
            Assert.That(handle.Voice.Source.time, Is.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator Pause_SetByGameDirectly_IsHonoured()
        {
            AudioHandle handle = AudioService.Play(CreateCue(_shortClipSeconds));

            AudioListener.pause = true;
            yield return new WaitForSecondsRealtime(_shortClipSeconds * 3f);

            Assert.That(AudioService.IsPlaying(handle), Is.True);

            AudioListener.pause = false;
            yield return WaitUntil(() => !AudioService.IsPlaying(handle));

            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Stop_WithFadeWhilePaused_StopsAtOnce()
        {
            AudioHandle handle = AudioService.Play(CreateLoopingCue());
            AudioService.Pause();

            AudioService.Stop(handle, _fadeSeconds);

            Assert.That(AudioService.IsPlaying(handle), Is.False);
            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator StopMusic_WithFadeWhilePaused_StopsAtOnce()
        {
            AudioService.PlayMusic(CreateLoopingCue(), 0f);
            AudioService.Pause();

            AudioService.StopMusic(_fadeSeconds);

            var data = new List<AudioVoiceData>();
            AudioService.GetData(data);
            Assert.That(AudioService.CurrentMusic, Is.Null);
            Assert.That(data.Count, Is.EqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pause_FadeOut_WaitsUntilResume()
        {
            AudioHandle handle = AudioService.Play(CreateLoopingCue());
            AudioService.Stop(handle, _fadeSeconds);
            yield return null;

            AudioService.Pause();
            float pausedVolume = handle.Voice.Source.volume;
            yield return new WaitForSecondsRealtime(0.3f);

            Assert.That(handle.Voice.Source.volume, Is.EqualTo(pausedVolume).Within(0.0001f));

            AudioService.Resume();
            yield return new WaitForSecondsRealtime(0.2f);

            Assert.That(handle.Voice.Source.volume, Is.LessThan(pausedVolume));
        }

        [UnityTest]
        public IEnumerator Pause_IgnorePauseCue_KeepsPlayingAndFinishes()
        {
            AudioCue cue = CreateCue(_shortClipSeconds, configuredCue => configuredCue.IgnorePause = true);
            AudioService.Pause();

            AudioHandle handle = AudioService.Play(cue);
            yield return null;

            Assert.That(handle.Voice.Source.isPlaying, Is.True);

            yield return WaitUntil(() => !AudioService.IsPlaying(handle));

            Assert.That(AudioService.IsPlaying(handle), Is.False);
            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Pause_IgnorePauseCue_FadesWhilePaused()
        {
            AudioHandle handle = AudioService.Play(CreateLoopingCue(configuredCue => configuredCue.IgnorePause = true));
            AudioService.Pause();
            float startVolume = handle.Voice.Source.volume;

            AudioService.Stop(handle, _fadeSeconds);
            yield return new WaitForSecondsRealtime(0.3f);

            Assert.That(handle.Voice.Source.volume, Is.LessThan(startVolume));
        }

        [UnityTest]
        public IEnumerator Pause_NonLoopingMusicPausedPastItsLength_IsKept()
        {
            AudioCue cue = CreateCue(_shortClipSeconds);
            AudioService.PlayMusic(cue, 0f);

            AudioService.Pause();
            yield return new WaitForSecondsRealtime(_shortClipSeconds * 3f);

            Assert.That(AudioService.CurrentMusic, Is.SameAs(cue), "Paused music was cleared as finished.");

            AudioService.Resume();
            yield return WaitUntil(() => AudioService.CurrentMusic == null);

            Assert.That(AudioService.CurrentMusic, Is.Null);
        }

        [UnityTest]
        public IEnumerator Pause_MusicCrossfade_WaitsUntilResume()
        {
            AudioService.PlayMusic(CreateLoopingCue(), 0f);
            AudioCue second = CreateLoopingCue();
            AudioService.PlayMusic(second, _fadeSeconds);
            yield return null;

            AudioService.Pause();
            var data = new List<AudioVoiceData>();
            AudioService.GetData(data);
            float pausedVolume = data.Find(entry => entry.Cue == second).Volume;

            yield return new WaitForSecondsRealtime(0.3f);

            AudioService.GetData(data);
            Assert.That(data.Find(entry => entry.Cue == second).Volume, Is.EqualTo(pausedVolume).Within(0.0001f));
        }

        [UnityTest]
        public IEnumerator Destroy_WhilePaused_UnpausesListener()
        {
            AudioService.Pause();

            Object.DestroyImmediate(AudioService.gameObject);

            Assert.That(AudioListener.pause, Is.False);
            yield return null;
        }
    }
}
