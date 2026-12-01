using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AngryKoala.Audio.Tests
{
    public sealed class AudioVoicePrefabTests
    {
        private const string _prefabGuid = "4db72bbbf43c89e46b96fd7ee4f07412";

        private GameObject _prefab;

        [SetUp]
        public void SetUp()
        {
            string path = AssetDatabase.GUIDToAssetPath(_prefabGuid);
            Assert.That(path, Is.Not.Empty, "The audio voice prefab was not found by its GUID.");

            _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(_prefab, Is.Not.Null);
        }

        [Test]
        public void Prefab_HasAudioVoice()
        {
            Assert.That(_prefab.GetComponent<AudioVoice>(), Is.Not.Null);
        }

        [Test]
        public void Prefab_HasAudioSource()
        {
            Assert.That(_prefab.GetComponent<AudioSource>(), Is.Not.Null);
        }

        [Test]
        public void Prefab_AudioSourceDoesNotPlayOnAwake()
        {
            Assert.That(_prefab.GetComponent<AudioSource>().playOnAwake, Is.False);
        }
    }
}
