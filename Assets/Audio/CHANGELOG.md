# Changelog

All notable changes to this package are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.0.0] - 2026-11-27

### Added

- `IAudioService` and `AudioService`: sound effects from pooled voices, with `Play` (at the service, at a position, or following a transform), `IsPlaying`, `Stop` with an optional fade, and `StopAll`.
- `AudioHandle`, which refers to one play. Stale handles do nothing.
- `AudioCue` ScriptableObject (menu `Angry Koala/Audio/Audio Cue`): clips picked at random without repeating the last, volume and pitch with variation, loop, 3D settings, Ignore Pause, Maximum Instances and Minimum Interval.
- Music with `PlayMusic` and `StopMusic`, crossfades, `CurrentMusic`, and music always on the Music channel.
- `AudioChannel` (Master, Music, Sfx) with volume (0 to 1) and mute for each channel.
- `Pause` and `Resume` through `AudioListener.pause`, with the Ignore Pause option on cues.
- `GetData` with `AudioVoiceData`, for tools.
- Audio Inspector window (menu `Angry Koala/Audio/Audio Inspector`), Play Mode only.
- Preview and Stop buttons on the `AudioCue` Inspector.
- `AudioVoice` prefab, `Assets/Audio/Prefabs/AudioVoice.prefab`, used as the pooled voice.
- Edit Mode and Play Mode tests in `Tests/Editor` and `Tests/Runtime`.
- Assembly definitions `AngryKoala.Audio`, `AngryKoala.Audio.Editor`, `AngryKoala.Audio.Tests.Editor` and `AngryKoala.Audio.Tests.Runtime`.
- `package.json` for distribution as a UPM package from `Assets/Audio`.
