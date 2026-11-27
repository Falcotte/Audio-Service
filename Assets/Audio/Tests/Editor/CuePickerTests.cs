using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace AngryKoala.Audio.Tests
{
    public sealed class CuePickerTests
    {
        private const int _pickCount = 200;

        private readonly List<Object> _createdObjects = new();

        private CuePicker _cuePicker;

        [SetUp]
        public void SetUp()
        {
            _cuePicker = new CuePicker(new Random(1234));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void PickClip_NoClips_ReturnsNull()
        {
            AudioCue cue = CreateCue(0);

            Assert.That(_cuePicker.PickClip(cue), Is.Null);
        }

        [Test]
        public void PickClip_OneClip_AlwaysReturnsIt()
        {
            AudioCue cue = CreateCue(1);

            for (int i = 0; i < 10; i++)
            {
                Assert.That(_cuePicker.PickClip(cue), Is.SameAs(cue.Clips[0]));
            }
        }

        [Test]
        public void PickClip_SeveralClips_NeverRepeatsTheLastClip()
        {
            AudioCue cue = CreateCue(2);
            AudioClip lastClip = _cuePicker.PickClip(cue);

            for (int i = 0; i < _pickCount; i++)
            {
                AudioClip clip = _cuePicker.PickClip(cue);

                Assert.That(clip, Is.Not.SameAs(lastClip));
                lastClip = clip;
            }
        }

        [Test]
        public void PickClip_SeveralClips_PicksEveryClip()
        {
            AudioCue cue = CreateCue(4);
            var pickedClips = new HashSet<AudioClip>();

            for (int i = 0; i < _pickCount; i++)
            {
                pickedClips.Add(_cuePicker.PickClip(cue));
            }

            Assert.That(pickedClips.Count, Is.EqualTo(4));
        }

        [Test]
        public void PickClip_TwoCues_TrackTheirLastClipSeparately()
        {
            AudioCue firstCue = CreateCue(2);
            AudioCue secondCue = CreateCue(2);
            AudioClip firstLastClip = _cuePicker.PickClip(firstCue);

            for (int i = 0; i < _pickCount; i++)
            {
                _cuePicker.PickClip(secondCue);
                AudioClip clip = _cuePicker.PickClip(firstCue);

                Assert.That(clip, Is.Not.SameAs(firstLastClip));
                firstLastClip = clip;
            }
        }

        [Test]
        public void PickClip_ClipsRemovedSinceLastPick_StillPicksAClip()
        {
            AudioCue cue = CreateCue(3);

            for (int i = 0; i < 20; i++)
            {
                _cuePicker.PickClip(cue);
            }

            cue.SetClips(new[] { cue.Clips[0] });

            Assert.That(_cuePicker.PickClip(cue), Is.SameAs(cue.Clips[0]));
        }

        [Test]
        public void PickVolume_NoVariation_ReturnsCueVolume()
        {
            AudioCue cue = CreateCue(1);
            cue.Volume = 0.6f;

            Assert.That(_cuePicker.PickVolume(cue), Is.EqualTo(0.6f));
        }

        [Test]
        public void PickVolume_WithVariation_StaysInRangeAndClamped()
        {
            AudioCue cue = CreateCue(1);
            cue.Volume = 0.9f;
            cue.VolumeVariation = 0.3f;

            for (int i = 0; i < _pickCount; i++)
            {
                float volume = _cuePicker.PickVolume(cue);

                Assert.That(volume, Is.InRange(0.6f, 1f));
            }
        }

        [Test]
        public void PickPitch_WithVariation_StaysInRange()
        {
            AudioCue cue = CreateCue(1);
            cue.Pitch = 1f;
            cue.PitchVariation = 0.2f;
            var hasVaried = false;

            for (int i = 0; i < _pickCount; i++)
            {
                float pitch = _cuePicker.PickPitch(cue);

                Assert.That(pitch, Is.InRange(0.8f, 1.2f));
                hasVaried |= !Mathf.Approximately(pitch, 1f);
            }

            Assert.That(hasVaried, Is.True);
        }

        [Test]
        public void PickPitch_BelowMinimum_IsClamped()
        {
            AudioCue cue = CreateCue(1);
            cue.Pitch = AudioCue.MinimumPitch;
            cue.PitchVariation = 1f;

            for (int i = 0; i < _pickCount; i++)
            {
                Assert.That(_cuePicker.PickPitch(cue), Is.GreaterThanOrEqualTo(AudioCue.MinimumPitch));
            }
        }

        [Test]
        public void Pick_NullCue_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _cuePicker.PickClip(null));
            Assert.Throws<ArgumentNullException>(() => _cuePicker.PickVolume(null));
            Assert.Throws<ArgumentNullException>(() => _cuePicker.PickPitch(null));
        }

        #region Utility

        private AudioCue CreateCue(int clipCount)
        {
            var cue = ScriptableObject.CreateInstance<AudioCue>();
            _createdObjects.Add(cue);

            var clips = new List<AudioClip>();

            for (int i = 0; i < clipCount; i++)
            {
                AudioClip clip = AudioClip.Create($"Clip{i}", 441, 1, 44100, false);
                _createdObjects.Add(clip);
                clips.Add(clip);
            }

            cue.SetClips(clips);
            return cue;
        }

        #endregion
    }
}
