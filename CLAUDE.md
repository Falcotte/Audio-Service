# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this repo is

Angry Koala Audio, a Unity package (`com.angrykoala.audio`, version 1.0.0) for sound effects from pooled voices, cue assets, music with crossfades, channel volumes and pause. The repo is a Unity project, and the package lives in it.

## Development Workflow

Building, running and testing all happen inside the Unity Editor (6000.6.4f1, from `ProjectSettings/ProjectVersion.txt`). Open the project in Unity, or drive the open editor with `unity command` (see the global editor automation rules). Open the solution in your IDE for code editing with IntelliSense.

Work happens on the `development` branch. `main` is the release branch.

To run the editor inspection tool: **Angry Koala > Audio > Audio Inspector** (Play Mode only).

Tests live in two places:

- `Assets/Audio/Tests/Editor`: Edit Mode tests (cue picking, channel volumes, the voice prefab).
- `Assets/Audio/Tests/Runtime`: Play Mode tests (sound effects, voice limits, music, pause).

Run them with the test filter `AngryKoala.Audio.Tests`, Edit Mode first and then Play Mode. Never run the two modes together. In the Unity CLI this is `unity command test run --mode editor --filter AngryKoala.Audio.Tests --async-tests true`, then `unity-wait.ps1 -Until tests`, and the same with `--mode playmode` after that. Check the command names with the preflight first. The Play Mode tests need Unity audio enabled and are ignored when it is not.

## Repository Layout

- `Assets/Audio/` is the package. It holds `package.json`, the runtime code in `Scripts/`, the Editor code in `Scripts/Editor/`, the voice prefab in `Prefabs/AudioVoice.prefab`, and the tests in `Tests/`. Consumers install it from git with `?path=/Assets/Audio#<tag>`.
- Inside `Scripts/`, the types are grouped into `Channels/`, `Cues/` and `Playback/`. `AudioService`, `IAudioService` and `AssemblyInfo.cs` stay at the root.
- `Assets/Demo/` is the demo scene, its scripts and its generated tones. It is outside the package and is not distributed with it.
- `Packages/manifest.json` lists the Services and Pooling modules from git, plus the Unity packages the project uses.
- `README.md` at the root is the user guide. `Assets/Audio/CHANGELOG.md` is the changelog.

## Distribution

The module is a UPM package whose root is `Assets/Audio`. It depends on `com.angrykoala.services` 2.0.0 and `com.angrykoala.pooling` 2.0.0, as declared in `package.json`. The project must also list both in its own `Packages/manifest.json`, because Unity does not resolve git dependencies between packages. The minimum Unity version is 6000.3 (`package.json`). Only 6000.6.4f1 is tested.

## Architecture

The package lives entirely under `Assets/Audio/`. Its namespace is `AngryKoala.Audio`.

### Assemblies

- `AngryKoala.Audio`: runtime code in `Scripts/`. References `AngryKoala.Pooling` and `AngryKoala.Services`.
- `AngryKoala.Audio.Editor`: `Scripts/Editor/`, Editor only. The Audio Inspector and the cue Inspector.
- `AngryKoala.Audio.Tests.Editor`: `Tests/Editor/`, Edit Mode tests.
- `AngryKoala.Audio.Tests.Runtime`: `Tests/Runtime/`, Play Mode tests.

### Public API

**`IAudioService`** (extends `IService`): `Play` (three overloads), `IsPlaying`, `Stop`, `StopAll`, `CurrentMusic`, `PlayMusic`, `StopMusic`, `Pause`, `Resume`, the channel volume and mute getters and setters, and `GetData(List<AudioVoiceData>)`.

**`AudioService`** (`sealed`, extends `BaseService<IAudioService>`): the implementation. Its Inspector fields are Voice Prefab, Maximum Voices (default 32), and the Master, Music and Sfx mixer groups.

**`AudioHandle`** (`readonly struct`): refers to one play. `AudioHandle.None` is the empty handle.

**`AudioCue`** (ScriptableObject, menu `Angry Koala/Audio/Audio Cue`): the clips and the playback settings. Its setters are internal, so the editor and tests set them through internal access.

**Data**: `AudioVoiceData` (`readonly struct`), filled by `GetData`.

**Enum**: `AudioChannel` (Master, Music, Sfx).

**`AudioVoice`** (`sealed`, `IPoolable`): the pooled voice component. Internal members hold its play state.

### Structure

- `AudioService` owns the active voices (`_activeVoices`), the minimum-interval times per cue, and the channel volumes. It plays through `IPoolService.Get` with the voice prefab, and returns voices with `Return`.
- `ChannelVolumes` (internal) holds the volumes and mutes and works out the output volume of each channel: Master, or Master times the channel.
- `CuePicker` (internal) picks a clip without repeating the last one, and picks the volume and pitch with their variation.
- `MusicPlayer` (internal) has two decks, so that a crossfade can fade one out while the other fades in.
- `VolumeFade` (internal) is the fade used by voices and decks.
- `AudioService.Update` ticks the fades and releases voices when their clips end. `LateUpdate` moves the voices that follow a target.

### Pause

`Pause` sets `AudioListener.pause` and remembers that the service did it, so that `OnDestroy` can resume it. A source with `ignoreListenerPause` (from the cue's Ignore Pause) is not held. A fade or a stop with a fade on a held source is done at once.

## Conventions and gotchas

- **The namespace hazard.** Inside any namespace under `AngryKoala`, the bare name `Audio` resolves to `AngryKoala.Audio`, not the Unity `UnityEngine.Audio` namespace. A file that uses `AudioMixerGroup` needs `using UnityEngine.Audio;` at the top, which is fine. Code under `AngryKoala` that means the Unity namespace must write `UnityEngine.Audio` in full.
- **Services resolution.** Resolve `IAudioService` in `Start` or later, with `ServiceLocator.Get`. `AudioService` resolves `IPoolService` itself the first time it plays.
- **Voices.** A voice is in use while `IsInUse` is true and its `PlayId` matches the handle. A stale handle therefore never stops a later play.
- **Documentation must match the code and the tests.** If behaviour changes, update `README.md`, `Assets/Audio/CHANGELOG.md` and the tests together.
