using UnityEditor;
using UnityEngine;

namespace AngryKoala.Audio
{
    [CustomEditor(typeof(AudioCue))]
    public sealed class AudioCueEditor : Editor
    {
        private GameObject _previewObject;
        private AudioSource _previewSource;

        private readonly CuePicker _cuePicker = new();

        private GUIContent _previewContent;
        private GUIContent _stopContent;

        private void OnEnable()
        {
            AssemblyReloadEvents.beforeAssemblyReload += DestroyPreview;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= DestroyPreview;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

            DestroyPreview();
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            _previewContent ??= new GUIContent("Preview");
            _stopContent ??= new GUIContent("Stop");

            AudioCue cue = (AudioCue)target;

            EditorGUILayout.Space();

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(cue.Clips.Count == 0))
                {
                    if (GUILayout.Button(_previewContent))
                    {
                        Preview(cue);
                    }
                }

                if (GUILayout.Button(_stopContent))
                {
                    DestroyPreview();
                }
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            DestroyPreview();
        }

        private void Preview(AudioCue cue)
        {
            DestroyPreview();

            AudioClip clip = _cuePicker.PickClip(cue);
            if (clip == null)
            {
                return;
            }

            _previewObject = new GameObject("Audio Cue Preview") { hideFlags = HideFlags.HideAndDontSave };
            _previewSource = _previewObject.AddComponent<AudioSource>();

            _previewSource.clip = clip;
            _previewSource.volume = _cuePicker.PickVolume(cue);
            _previewSource.pitch = _cuePicker.PickPitch(cue);
            _previewSource.loop = cue.Loop;
            _previewSource.spatialBlend = 0f;
            _previewSource.playOnAwake = false;
            _previewSource.ignoreListenerPause = true;
            _previewSource.Play();
        }

        private void DestroyPreview()
        {
            if (_previewObject != null)
            {
                DestroyImmediate(_previewObject);
            }

            _previewObject = null;
            _previewSource = null;
        }
    }
}
