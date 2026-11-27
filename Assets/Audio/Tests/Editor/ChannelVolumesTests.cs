using System;
using NUnit.Framework;

namespace AngryKoala.Audio.Tests
{
    public sealed class ChannelVolumesTests
    {
        private ChannelVolumes _channelVolumes;

        [SetUp]
        public void SetUp()
        {
            _channelVolumes = new ChannelVolumes();
        }

        [TestCase(AudioChannel.Master)]
        [TestCase(AudioChannel.Music)]
        [TestCase(AudioChannel.Sfx)]
        public void NewChannel_IsFullVolumeAndNotMuted(AudioChannel channel)
        {
            Assert.That(_channelVolumes.GetVolume(channel), Is.EqualTo(1f));
            Assert.That(_channelVolumes.IsMuted(channel), Is.False);
            Assert.That(_channelVolumes.GetOutputVolume(channel), Is.EqualTo(1f));
        }

        [TestCase(-0.5f, 0f)]
        [TestCase(0.25f, 0.25f)]
        [TestCase(1.5f, 1f)]
        public void SetVolume_ClampsToZeroToOne(float volume, float expected)
        {
            _channelVolumes.SetVolume(AudioChannel.Sfx, volume);

            Assert.That(_channelVolumes.GetVolume(AudioChannel.Sfx), Is.EqualTo(expected));
        }

        [Test]
        public void GetOutputVolume_MultipliesChannelByMaster()
        {
            _channelVolumes.SetVolume(AudioChannel.Master, 0.5f);
            _channelVolumes.SetVolume(AudioChannel.Music, 0.4f);

            Assert.That(_channelVolumes.GetOutputVolume(AudioChannel.Music), Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(_channelVolumes.GetOutputVolume(AudioChannel.Sfx), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(_channelVolumes.GetOutputVolume(AudioChannel.Master), Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void SetMuted_Channel_SilencesOnlyThatChannel()
        {
            _channelVolumes.SetMuted(AudioChannel.Sfx, true);

            Assert.That(_channelVolumes.GetOutputVolume(AudioChannel.Sfx), Is.EqualTo(0f));
            Assert.That(_channelVolumes.GetOutputVolume(AudioChannel.Music), Is.EqualTo(1f));
        }

        [Test]
        public void SetMuted_Master_SilencesEveryChannel()
        {
            _channelVolumes.SetMuted(AudioChannel.Master, true);

            Assert.That(_channelVolumes.GetOutputVolume(AudioChannel.Master), Is.EqualTo(0f));
            Assert.That(_channelVolumes.GetOutputVolume(AudioChannel.Music), Is.EqualTo(0f));
            Assert.That(_channelVolumes.GetOutputVolume(AudioChannel.Sfx), Is.EqualTo(0f));
        }

        [Test]
        public void SetMuted_KeepsVolumeForWhenUnmuted()
        {
            _channelVolumes.SetVolume(AudioChannel.Music, 0.3f);
            _channelVolumes.SetMuted(AudioChannel.Music, true);
            _channelVolumes.SetMuted(AudioChannel.Music, false);

            Assert.That(_channelVolumes.GetVolume(AudioChannel.Music), Is.EqualTo(0.3f));
            Assert.That(_channelVolumes.GetOutputVolume(AudioChannel.Music), Is.EqualTo(0.3f).Within(0.0001f));
        }

        [Test]
        public void GetVolume_UnknownChannel_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _channelVolumes.GetVolume((AudioChannel)99));
        }
    }
}
