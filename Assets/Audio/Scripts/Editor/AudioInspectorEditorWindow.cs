using System;
using System.Collections.Generic;
using AngryKoala.Services;
using UnityEditor;
using UnityEngine;

namespace AngryKoala.Audio
{
    public sealed class AudioInspectorEditorWindow : EditorWindow
    {
        private IAudioService _service;

        private double _nextRepaintTime;

        private Vector2 _scroll;

        private readonly List<AudioVoiceData> _voices = new();

        private const double _autoRefreshInterval = 0.05;

        private const float _horizontalPadding = 12f;
        private const float _sectionSpacing = 8f;
        private const float _labelWidth = 70f;
        private const float _muteWidth = 60f;
        private const float _rowHeight = 22f;
        private const float _headerHeight = 22f;
        private const float _cellPadX = 6f;
        private const float _channelColumnWidth = 70f;
        private const float _volumeColumnWidth = 70f;
        private const float _timeColumnWidth = 110f;
        private const float _loopColumnWidth = 60f;

        private static readonly AudioChannel[] _channels =
        {
            AudioChannel.Master,
            AudioChannel.Music,
            AudioChannel.Sfx
        };

        private static GUIStyle _headerStyle;
        private static GUIStyle _cellStyle;
        private static GUIStyle _sectionStyle;

        private static Texture2D _darkTexture;
        private static Texture2D _lightTexture;

        private void OnEnable()
        {
            GetService();

            _nextRepaintTime = EditorApplication.timeSinceStartup + _autoRefreshInterval;

            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        [MenuItem("Angry Koala/Audio/Audio Inspector")]
        private static void OpenWindow()
        {
            AudioInspectorEditorWindow window = GetWindow<AudioInspectorEditorWindow>("Audio Inspector");

            window.minSize = new Vector2(640f, 420f);
            window.Show();
        }

        private void GetService()
        {
            if (!EditorApplication.isPlaying)
            {
                _service = null;
                return;
            }

            if (!HasLiveService())
            {
                ServiceLocator.TryGet(out _service);
            }
        }

        private void OnEditorUpdate()
        {
            if (!EditorApplication.isPlaying)
            {
                return;
            }

            if (!HasLiveService())
            {
                GetService();
            }

            double now = EditorApplication.timeSinceStartup;
            if (now >= _nextRepaintTime)
            {
                Repaint();
                _nextRepaintTime = now + _autoRefreshInterval;
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            switch (state)
            {
                case PlayModeStateChange.EnteredPlayMode:
                    GetService();
                    Repaint();
                    break;

                case PlayModeStateChange.ExitingPlayMode:
                    _service = null;
                    Repaint();
                    break;
            }
        }

        private void OnGUI()
        {
            SetGUIStyles();

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to inspect audio.", MessageType.Info);
                return;
            }

            if (!HasLiveService())
            {
                EditorGUILayout.HelpBox("AudioService not found in the scene.", MessageType.Warning);
                return;
            }

            if (Event.current.type == EventType.Layout)
            {
                _service.GetData(_voices);
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            DrawPause();
            DrawChannels();
            DrawMusic();
            DrawSoundEffects();

            EditorGUILayout.EndScrollView();
        }

        private void DrawPause()
        {
            DrawSectionTitle("Pause");

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(_horizontalPadding);

                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    bool isPaused = AudioListener.pause;

                    GUILayout.Label(isPaused ? "Paused" : "Not paused");
                    GUILayout.FlexibleSpace();

                    if (GUILayout.Button(isPaused ? "Resume" : "Pause", GUILayout.Width(100f)))
                    {
                        if (isPaused)
                        {
                            _service.Resume();
                        }
                        else
                        {
                            _service.Pause();
                        }
                    }
                }

                GUILayout.Space(_horizontalPadding);
            }
        }

        private void DrawChannels()
        {
            DrawSectionTitle("Channels");

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(_horizontalPadding);

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    foreach (AudioChannel channel in _channels)
                    {
                        DrawChannel(channel);
                    }
                }

                GUILayout.Space(_horizontalPadding);
            }
        }

        private void DrawChannel(AudioChannel channel)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(channel.ToString(), GUILayout.Width(_labelWidth));

                EditorGUI.BeginChangeCheck();
                float volume = EditorGUILayout.Slider(_service.GetVolume(channel), 0f, 1f);
                if (EditorGUI.EndChangeCheck())
                {
                    _service.SetVolume(channel, volume);
                }

                EditorGUI.BeginChangeCheck();
                bool muted = GUILayout.Toggle(_service.IsMuted(channel), "Mute", EditorStyles.miniButton,
                    GUILayout.Width(_muteWidth));
                if (EditorGUI.EndChangeCheck())
                {
                    _service.SetMuted(channel, muted);
                }
            }
        }

        private void DrawMusic()
        {
            DrawSectionTitle("Music");

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(_horizontalPadding);

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        AudioCue currentMusic = _service.CurrentMusic;

                        GUILayout.Label("Current", GUILayout.Width(_labelWidth));
                        GUILayout.Label(currentMusic != null ? currentMusic.name : "None");
                        GUILayout.FlexibleSpace();

                        using (new EditorGUI.DisabledScope(currentMusic == null))
                        {
                            if (GUILayout.Button("Stop Music", GUILayout.Width(100f)))
                            {
                                _service.StopMusic();
                            }
                        }
                    }

                    DrawVoiceTable(true);
                }

                GUILayout.Space(_horizontalPadding);
            }
        }

        private void DrawSoundEffects()
        {
            DrawSectionTitle("Sound Effects");

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(_horizontalPadding);

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label($"Playing: {CountVoices(false)}");
                        GUILayout.FlexibleSpace();

                        if (GUILayout.Button("Stop All", GUILayout.Width(100f)))
                        {
                            _service.StopAll();
                        }
                    }

                    DrawVoiceTable(false);
                }

                GUILayout.Space(_horizontalPadding);
            }
        }

        private void DrawVoiceTable(bool isMusic)
        {
            Rect headerRect = GUILayoutUtility.GetRect(0f, _headerHeight, GUILayout.ExpandWidth(true));
            DrawRow(headerRect, "Cue", "Clip", "Channel", "Volume", "Time", "Loop", _headerStyle);

            foreach (AudioVoiceData voice in _voices)
            {
                if (voice.IsMusic != isMusic)
                {
                    continue;
                }

                Rect rowRect = GUILayoutUtility.GetRect(0f, _rowHeight, GUILayout.ExpandWidth(true));
                DrawRow(rowRect, GetCueName(voice), GetClipName(voice), voice.Channel.ToString(),
                    voice.Volume.ToString("F2"), GetTimeText(voice), voice.IsLooping ? "Yes" : "No", _cellStyle);
            }
        }

        private static void DrawRow(Rect rect, string cue, string clip, string channel, string volume, string time,
            string loop, GUIStyle style)
        {
            float flexibleWidth = rect.width - _channelColumnWidth - _volumeColumnWidth - _timeColumnWidth -
                                  _loopColumnWidth;
            float cueWidth = Mathf.Floor(flexibleWidth * 0.5f);
            float clipWidth = flexibleWidth - cueWidth;

            float x = rect.x;

            x = DrawCell(rect, x, cueWidth, cue, style, _darkTexture);
            x = DrawCell(rect, x, clipWidth, clip, style, _lightTexture);
            x = DrawCell(rect, x, _channelColumnWidth, channel, style, _darkTexture);
            x = DrawCell(rect, x, _volumeColumnWidth, volume, style, _lightTexture);
            x = DrawCell(rect, x, _timeColumnWidth, time, style, _darkTexture);
            DrawCell(rect, x, _loopColumnWidth, loop, style, _lightTexture);
        }

        private static float DrawCell(Rect rowRect, float x, float width, string text, GUIStyle style,
            Texture2D background)
        {
            Rect cellRect = new Rect(x, rowRect.y, width, rowRect.height);
            GUI.DrawTexture(cellRect, background, ScaleMode.StretchToFill);

            Rect labelRect = new Rect(cellRect.x + _cellPadX, cellRect.y, cellRect.width - _cellPadX * 2f,
                cellRect.height);
            GUI.Label(labelRect, text, style);

            return x + width;
        }

        private void DrawSectionTitle(string title)
        {
            GUILayout.Space(_sectionSpacing);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(_horizontalPadding);
                GUILayout.Label(title, _sectionStyle);
            }
        }

        private int CountVoices(bool isMusic)
        {
            int count = 0;

            foreach (AudioVoiceData voice in _voices)
            {
                if (voice.IsMusic == isMusic)
                {
                    count++;
                }
            }

            return count;
        }

        private bool HasLiveService()
        {
            return _service is UnityEngine.Object serviceObject ? serviceObject != null : _service != null;
        }

        #region Utility

        private void SetGUIStyles()
        {
            if (_headerStyle != null && _darkTexture != null)
            {
                return;
            }

            _headerStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleLeft };
            _cellStyle = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft };
            _sectionStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = Mathf.Max(12, EditorStyles.boldLabel.fontSize + 1)
            };

            _darkTexture = SetTexture(new Color(0.18f, 0.18f, 0.18f, 1f));
            _lightTexture = SetTexture(new Color(0.26f, 0.26f, 0.26f, 1f));
        }

        private static Texture2D SetTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();

            return texture;
        }

        private static string GetCueName(AudioVoiceData voice)
        {
            return voice.Cue != null ? voice.Cue.name : "-";
        }

        private static string GetClipName(AudioVoiceData voice)
        {
            return voice.Clip != null ? voice.Clip.name : "-";
        }

        private static string GetTimeText(AudioVoiceData voice)
        {
            float length = voice.Clip != null ? voice.Clip.length : 0f;

            return $"{voice.Time:F2} / {length:F2}s";
        }

        #endregion
    }
}
