using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace AngryKoala.Audio.Tests
{
    public sealed class SfxVoiceLimitTests : AudioServiceTestBase
    {
        private const int _maximumVoices = 2;

        protected override int GetMaximumVoices()
        {
            return _maximumVoices;
        }

        [UnityTest]
        public IEnumerator Play_OverMaximumVoices_CutsOldest()
        {
            AudioHandle first = AudioService.Play(CreateLoopingCue());
            AudioHandle second = AudioService.Play(CreateLoopingCue());
            AudioHandle third = AudioService.Play(CreateLoopingCue());

            Assert.That(AudioService.IsPlaying(first), Is.False);
            Assert.That(AudioService.IsPlaying(second), Is.True);
            Assert.That(AudioService.IsPlaying(third), Is.True);
            Assert.That(GetVoicesInUse(), Is.EqualTo(_maximumVoices));
            yield return null;
        }
    }
}
