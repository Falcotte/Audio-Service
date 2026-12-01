using System;
using System.Collections;
using System.Collections.Generic;
using AngryKoala.Pooling;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace AngryKoala.Audio.Tests
{
    public abstract class AudioServiceTestBase
    {
        protected const float _shortClipSeconds = 0.2f;
        protected const float _longClipSeconds = 5f;
        protected const float _waitTimeoutSeconds = 3f;

        protected AudioService AudioService { get; private set; }
        protected PoolService PoolService { get; private set; }

        private readonly List<Object> _createdObjects = new();

        private GameObject _audioServiceObject;
        private GameObject _poolServiceObject;
        private GameObject _voiceTemplate;
        private GameObject _listenerObject;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AssertUnityAudioIsAvailable();

            _listenerObject = new GameObject("Test Listener");
            _listenerObject.AddComponent<AudioListener>();

            _poolServiceObject = new GameObject("Test Pool Service");
            PoolService = _poolServiceObject.AddComponent<PoolService>();

            _voiceTemplate = new GameObject("Test Audio Voice");
            _voiceTemplate.SetActive(false);
            _voiceTemplate.AddComponent<AudioSource>().playOnAwake = false;
            var voicePrefab = _voiceTemplate.AddComponent<AudioVoice>();

            _audioServiceObject = new GameObject("Test Audio Service");
            _audioServiceObject.SetActive(false);
            AudioService = _audioServiceObject.AddComponent<AudioService>();
            AudioService.Configure(voicePrefab, GetMaximumVoices());
            _audioServiceObject.SetActive(true);

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DestroyObject(_audioServiceObject);
            DestroyObject(_poolServiceObject);
            DestroyObject(_voiceTemplate);
            DestroyObject(_listenerObject);

            foreach (Object createdObject in _createdObjects)
            {
                DestroyObject(createdObject);
            }

            _createdObjects.Clear();
            AudioListener.pause = false;
            AudioService = null;
            PoolService = null;

            yield return null;
        }

        protected virtual int GetMaximumVoices()
        {
            return 32;
        }

        protected AudioClip CreateClip(float seconds)
        {
            const int sampleRate = 44100;
            const float frequency = 440f;

            int sampleCount = Mathf.CeilToInt(seconds * sampleRate);
            var samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / sampleRate) * 0.5f;
            }

            var clip = AudioClip.Create("Test Clip", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            _createdObjects.Add(clip);

            return clip;
        }

        protected AudioCue CreateCue(float clipSeconds, Action<AudioCue> configure = null)
        {
            var cue = ScriptableObject.CreateInstance<AudioCue>();
            cue.name = "Test Cue";
            cue.SetClips(new[] { CreateClip(clipSeconds) });
            configure?.Invoke(cue);
            _createdObjects.Add(cue);

            return cue;
        }

        protected AudioCue CreateLoopingCue(Action<AudioCue> configure = null)
        {
            return CreateCue(_longClipSeconds, cue =>
            {
                cue.Loop = true;
                configure?.Invoke(cue);
            });
        }

        protected GameObject CreateGameObject(string objectName)
        {
            var gameObject = new GameObject(objectName);
            _createdObjects.Add(gameObject);

            return gameObject;
        }

        protected int GetVoicesInUse()
        {
            var data = new List<PoolData>();
            PoolService.GetData(data);

            int inUseCount = 0;

            for (int i = 0; i < data.Count; i++)
            {
                inUseCount += data[i].InUseCount;
            }

            return inUseCount;
        }

        protected static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds = _waitTimeoutSeconds)
        {
            float endTime = Time.realtimeSinceStartup + timeoutSeconds;

            while (!condition() && Time.realtimeSinceStartup < endTime)
            {
                yield return null;
            }
        }

        private static void AssertUnityAudioIsAvailable()
        {
            var probeObject = new GameObject("Audio Probe");
            var probeSource = probeObject.AddComponent<AudioSource>();
            var probeClip = AudioClip.Create("Audio Probe Clip", 4410, 1, 44100, false);
            probeClip.SetData(new float[4410], 0);
            probeSource.clip = probeClip;
            probeSource.Play();
            bool isPlaying = probeSource.isPlaying;

            Object.DestroyImmediate(probeObject);
            Object.DestroyImmediate(probeClip);

            if (!isPlaying)
            {
                Assert.Ignore("Unity audio is disabled or unavailable in this environment.");
            }
        }

        private static void DestroyObject(Object target)
        {
            if (target != null)
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
