using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.Audio.Tests
{
    public sealed class SfxPlaybackTests : AudioServiceTestBase
    {
        private const float _tolerance = 0.001f;

        [UnityTest]
        public IEnumerator Play_ReturnsPlayingHandle()
        {
            AudioCue cue = CreateLoopingCue();

            AudioHandle handle = AudioService.Play(cue);

            Assert.That(AudioService.IsPlaying(handle), Is.True);
            Assert.That(handle.Voice.Source.isPlaying, Is.True);
            Assert.That(GetVoicesInUse(), Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Play_NoneHandleIsNotPlaying()
        {
            Assert.That(AudioService.IsPlaying(AudioHandle.None), Is.False);
            AudioService.Stop(AudioHandle.None);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Play_ClipEnds_VoiceReturnsToPool()
        {
            AudioCue cue = CreateCue(_shortClipSeconds);
            float startTime = Time.realtimeSinceStartup;

            AudioHandle handle = AudioService.Play(cue);
            Assert.That(GetVoicesInUse(), Is.EqualTo(1));

            yield return WaitUntil(() => !AudioService.IsPlaying(handle));

            float playedSeconds = Time.realtimeSinceStartup - startTime;
            Assert.That(AudioService.IsPlaying(handle), Is.False);
            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
            Assert.That(playedSeconds, Is.GreaterThanOrEqualTo(_shortClipSeconds * 0.8f),
                "The voice was released before its clip could have finished.");
        }

        [UnityTest]
        public IEnumerator Play_OneShot_KeepsPlayingWhileClipPlays()
        {
            AudioHandle handle = AudioService.Play(CreateCue(_longClipSeconds));

            yield return null;
            yield return null;
            yield return null;

            Assert.That(AudioService.IsPlaying(handle), Is.True);
            Assert.That(handle.Voice.Source.isPlaying, Is.True);
            Assert.That(GetVoicesInUse(), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Play_LoopingCue_KeepsPlayingPastClipLength()
        {
            AudioCue cue = CreateCue(_shortClipSeconds, configuredCue => configuredCue.Loop = true);

            AudioHandle handle = AudioService.Play(cue);

            yield return new WaitForSecondsRealtime(_shortClipSeconds * 3f);

            Assert.That(AudioService.IsPlaying(handle), Is.True);
            Assert.That(handle.Voice.Source.isPlaying, Is.True);
        }

        [UnityTest]
        public IEnumerator Stop_Immediately_ReleasesVoice()
        {
            AudioHandle handle = AudioService.Play(CreateLoopingCue());

            AudioService.Stop(handle);

            Assert.That(AudioService.IsPlaying(handle), Is.False);
            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stop_WithFade_LowersVolumeThenStops()
        {
            AudioHandle handle = AudioService.Play(CreateLoopingCue());
            float startVolume = handle.Voice.Source.volume;

            AudioService.Stop(handle, 2f);

            yield return new WaitForSecondsRealtime(0.2f);

            Assert.That(AudioService.IsPlaying(handle), Is.True);
            Assert.That(handle.Voice.Source.volume, Is.LessThan(startVolume));

            yield return WaitUntil(() => !AudioService.IsPlaying(handle), 5f);

            Assert.That(AudioService.IsPlaying(handle), Is.False);
            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Stop_StaleHandle_DoesNotStopNextPlay()
        {
            AudioCue cue = CreateLoopingCue();
            AudioHandle first = AudioService.Play(cue);
            AudioService.Stop(first);

            AudioHandle second = AudioService.Play(cue);
            Assert.That(second.Voice, Is.SameAs(first.Voice), "The voice should be reused for this test to mean anything.");

            AudioService.Stop(first);

            Assert.That(AudioService.IsPlaying(first), Is.False);
            Assert.That(AudioService.IsPlaying(second), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StopAll_StopsEveryVoice()
        {
            AudioHandle first = AudioService.Play(CreateLoopingCue());
            AudioHandle second = AudioService.Play(CreateLoopingCue());

            AudioService.StopAll();

            Assert.That(AudioService.IsPlaying(first), Is.False);
            Assert.That(AudioService.IsPlaying(second), Is.False);
            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Play_AtPosition_PlacesVoice()
        {
            var position = new Vector3(3f, 4f, 5f);

            AudioHandle handle = AudioService.Play(CreateLoopingCue(), position);

            Assert.That(Vector3.Distance(handle.Voice.transform.position, position), Is.LessThan(_tolerance));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Play_FollowTarget_FollowsMovingTarget()
        {
            GameObject target = CreateGameObject("Follow Target");
            AudioHandle handle = AudioService.Play(CreateLoopingCue(), target.transform);

            target.transform.position = new Vector3(1f, 2f, 3f);
            yield return null;

            Assert.That(Vector3.Distance(handle.Voice.transform.position, target.transform.position),
                Is.LessThan(_tolerance));

            target.transform.position = new Vector3(-4f, 0f, 7f);
            yield return null;

            Assert.That(Vector3.Distance(handle.Voice.transform.position, target.transform.position),
                Is.LessThan(_tolerance));
        }

        [UnityTest]
        public IEnumerator Play_FollowTargetDestroyed_VoiceKeepsPlayingInPlace()
        {
            GameObject target = CreateGameObject("Follow Target");
            AudioHandle handle = AudioService.Play(CreateLoopingCue(), target.transform);

            target.transform.position = new Vector3(2f, 2f, 2f);
            yield return null;
            Vector3 lastPosition = handle.Voice.transform.position;

            UnityEngine.Object.DestroyImmediate(target);
            yield return null;
            yield return null;

            Assert.That(AudioService.IsPlaying(handle), Is.True);
            Assert.That(Vector3.Distance(handle.Voice.transform.position, lastPosition), Is.LessThan(_tolerance));
        }

        [UnityTest]
        public IEnumerator Play_MaximumInstances_CutsOldestCopyOnly()
        {
            AudioCue limitedCue = CreateLoopingCue(cue => cue.MaximumInstances = 2);
            AudioCue otherCue = CreateLoopingCue();

            AudioHandle firstCopy = AudioService.Play(limitedCue);
            AudioHandle secondCopy = AudioService.Play(limitedCue);
            AudioHandle other = AudioService.Play(otherCue);
            AudioHandle thirdCopy = AudioService.Play(limitedCue);

            Assert.That(AudioService.IsPlaying(firstCopy), Is.False);
            Assert.That(AudioService.IsPlaying(secondCopy), Is.True);
            Assert.That(AudioService.IsPlaying(thirdCopy), Is.True);
            Assert.That(AudioService.IsPlaying(other), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Play_MinimumInterval_DropsPlayThatIsTooSoon()
        {
            AudioCue cue = CreateLoopingCue(configuredCue => configuredCue.MinimumInterval = 10f);

            AudioHandle first = AudioService.Play(cue);
            AudioHandle second = AudioService.Play(cue);

            Assert.That(AudioService.IsPlaying(first), Is.True);
            Assert.That(AudioService.IsPlaying(second), Is.False);
            Assert.That(GetVoicesInUse(), Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Volume_ChannelVolumeAndMute_AreAppliedToSource()
        {
            AudioHandle handle = AudioService.Play(CreateLoopingCue());
            AudioSource source = handle.Voice.Source;
            Assert.That(source.volume, Is.EqualTo(1f).Within(_tolerance));

            AudioService.SetVolume(AudioChannel.Sfx, 0.5f);
            Assert.That(source.volume, Is.EqualTo(0.5f).Within(_tolerance));

            AudioService.SetVolume(AudioChannel.Master, 0.5f);
            Assert.That(source.volume, Is.EqualTo(0.25f).Within(_tolerance));

            AudioService.SetMuted(AudioChannel.Sfx, true);
            Assert.That(source.volume, Is.EqualTo(0f).Within(_tolerance));

            AudioService.SetMuted(AudioChannel.Sfx, false);
            Assert.That(source.volume, Is.EqualTo(0.25f).Within(_tolerance));

            AudioHandle next = AudioService.Play(CreateLoopingCue());
            Assert.That(next.Voice.Source.volume, Is.EqualTo(0.25f).Within(_tolerance));

            yield return null;

            Assert.That(source.volume, Is.EqualTo(0.25f).Within(_tolerance));
        }

        [UnityTest]
        public IEnumerator Play_CueSettings_ReachAudioSource()
        {
            AudioCue cue = CreateLoopingCue(configuredCue =>
            {
                configuredCue.Pitch = 1.5f;
                configuredCue.SpatialBlend = 0.7f;
                configuredCue.MinimumDistance = 2f;
                configuredCue.MaximumDistance = 30f;
                configuredCue.IgnorePause = true;
            });

            AudioHandle handle = AudioService.Play(cue);
            AudioSource source = handle.Voice.Source;

            Assert.That(source.pitch, Is.EqualTo(1.5f).Within(_tolerance));
            Assert.That(source.loop, Is.True);
            Assert.That(source.spatialBlend, Is.EqualTo(0.7f).Within(_tolerance));
            Assert.That(source.minDistance, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(source.maxDistance, Is.EqualTo(30f).Within(_tolerance));
            Assert.That(source.ignoreListenerPause, Is.True);
            Assert.That(source.playOnAwake, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Play_NullCue_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => AudioService.Play((AudioCue)null));
            Assert.Throws<ArgumentNullException>(() => AudioService.Play((AudioCue)null, Vector3.zero));
            Assert.Throws<ArgumentNullException>(() => AudioService.Play(CreateLoopingCue(), (Transform)null));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Play_CueWithoutClips_WarnsAndReturnsNoPlay()
        {
            AudioCue cue = CreateCue(_shortClipSeconds, configuredCue => configuredCue.SetClips(new AudioClip[0]));
            cue.name = "Empty Test Cue";
            LogAssert.Expect(LogType.Warning, new Regex("Empty Test Cue"));

            AudioHandle handle = AudioService.Play(cue);

            Assert.That(AudioService.IsPlaying(handle), Is.False);
            Assert.That(GetVoicesInUse(), Is.EqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Play_AfterOutsideReturnAll_WorksWithoutErrors()
        {
            AudioCue cue = CreateLoopingCue();
            AudioHandle handle = AudioService.Play(cue);

            PoolService.ReturnAll();

            Assert.That(AudioService.IsPlaying(handle), Is.False);
            yield return null;

            AudioHandle next = AudioService.Play(cue);
            yield return null;

            Assert.That(AudioService.IsPlaying(next), Is.True);
            Assert.That(AudioService.IsPlaying(handle), Is.False);

            var data = new List<AudioVoiceData>();
            AudioService.GetData(data);
            Assert.That(data.Count, Is.EqualTo(1));
            Assert.That(GetVoicesInUse(), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator GetData_ListsActiveVoices()
        {
            AudioCue loopingCue = CreateLoopingCue();
            AudioCue oneShotCue = CreateCue(_longClipSeconds);
            AudioService.Play(loopingCue);
            AudioService.Play(oneShotCue);

            var data = new List<AudioVoiceData>();
            AudioService.GetData(data);

            Assert.That(data.Count, Is.EqualTo(2));
            Assert.That(data[0].Cue, Is.SameAs(loopingCue));
            Assert.That(data[0].IsLooping, Is.True);
            Assert.That(data[0].Clip, Is.Not.Null);
            Assert.That(data[0].Channel, Is.EqualTo(AudioChannel.Sfx));
            Assert.That(data[1].Cue, Is.SameAs(oneShotCue));
            Assert.That(data[1].IsLooping, Is.False);
            yield return null;
        }
    }
}
