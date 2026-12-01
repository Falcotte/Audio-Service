# Angry Koala Audio

An audio service for Unity. Sound effects play from pooled voices, each described by an `AudioCue` asset. Music plays with crossfades. Channels (Master, Music and Sfx) have their own volume and mute, and the whole service can pause. The module depends on the Services and Pooling modules.

**Use it for**

- Sound effects that play often and may overlap, such as clicks, coins and footsteps, with pitch and volume variation.
- Music that changes with the game state, with crossfades between tracks.
- Keeping a limit on how many copies of a sound play at once.

**Do not use it for**

- Mixing and effects inside an `AudioMixer`. The service sets the mixer group of each voice but builds no mixer graph.
- Saving settings. The service keeps volumes in memory only.

## Install

Add the package to the project's `Packages/manifest.json`. The Services and Pooling modules must be listed too:

```json
"com.angrykoala.audio": "https://github.com/Falcotte/Audio-Service.git?path=/Assets/Audio#v1.0.0",
"com.angrykoala.pooling": "https://github.com/Falcotte/Pool-Service.git?path=/Assets/Pooling#v2.0.0",
"com.angrykoala.services": "https://github.com/Falcotte/Service-Locator.git?path=/Assets/Services#v2.0.0"
```

Unity does not resolve git dependencies between packages. Each AngryKoala module must be listed in the project's own `manifest.json`.

Minimum Unity version: 6000.3 (from `package.json`). Developed on Unity 6000.6.4f1.

**Setup**

1. Add a GameObject to the scene with a `PoolService` and an `AudioService` component. `AudioService` needs the pool service, so the pool service must be in the scene.
2. On `AudioService`, set **Voice Prefab** to `Assets/Audio/Prefabs/AudioVoice.prefab`. In a package install, the path is `Packages/com.angrykoala.audio/Prefabs/AudioVoice.prefab`.
3. **Maximum Voices** is the number of sound effects that can play at once. The default is 32.
4. The mixer groups are optional: **Master Mixer Group**, **Music Mixer Group** and **Sfx Mixer Group**. A channel without its own group uses the master group. With no groups set, voices are not routed to a mixer. Volume does not need a mixer, because the service works it out in code (cue volume, times channel volume, times master volume).

## Public interface

```csharp
public interface IAudioService : IService
{
    // Plays a sound effect at the service's position, or at the given position or following a transform.
    AudioHandle Play(AudioCue cue);
    AudioHandle Play(AudioCue cue, Vector3 position);
    AudioHandle Play(AudioCue cue, Transform followTarget);

    // True while the handle's sound is still playing.
    bool IsPlaying(AudioHandle handle);

    // Stops one sound effect, fading it out over fadeSeconds.
    void Stop(AudioHandle handle, float fadeSeconds = 0f);

    // Stops every sound effect. Music keeps playing; stop it with StopMusic.
    void StopAll(float fadeSeconds = 0f);

    // The cue that is playing as music, or null.
    AudioCue CurrentMusic { get; }

    // Plays a cue as music on the Music channel, crossfading from the current track.
    void PlayMusic(AudioCue cue, float crossfadeSeconds = 1f);

    void StopMusic(float fadeSeconds = 1f);

    // Pauses every sound effect and the music through AudioListener.pause, except cues marked Ignore Pause.
    void Pause();

    void Resume();

    float GetVolume(AudioChannel channel);
    void SetVolume(AudioChannel channel, float volume);   // 0 to 1, clamped.
    bool IsMuted(AudioChannel channel);
    void SetMuted(AudioChannel channel, bool muted);      // Muting keeps the volume.

    // Clears the list and fills it with one AudioVoiceData per playing sound and music track. Meant for tools.
    void GetData(List<AudioVoiceData> results);
}

// The handle to one play. Stale handles do nothing.
public readonly struct AudioHandle
{
    public static AudioHandle None { get; }
}

// A sound effect or music cue, created from Create > Angry Koala > Audio > Audio Cue.
public sealed class AudioCue : ScriptableObject
{
    public IReadOnlyList<AudioClip> Clips { get; }
    public AudioChannel Channel { get; }         // Sfx by default. Music always plays on the Music channel.
    public float Volume { get; }                 // 0 to 1.
    public float VolumeVariation { get; }        // Random offset of up to this amount either way.
    public float Pitch { get; }                  // 0.1 to 3.
    public float PitchVariation { get; }         // Random offset of up to this amount either way.
    public bool Loop { get; }
    public float SpatialBlend { get; }          // 0 is 2D, 1 is 3D.
    public float MinimumDistance { get; }       // 3D attenuation, in units.
    public float MaximumDistance { get; }       // 3D attenuation, in units.
    public bool IgnorePause { get; }            // Keeps playing while the service is paused.
    public int MaximumInstances { get; }        // 0 means no limit.
    public float MinimumInterval { get; }       // Seconds between two plays of this cue.
}

public enum AudioChannel { Master, Music, Sfx }
```

`AudioVoiceData` is the struct that `GetData` fills. It has the cue, the clip, the channel, the volume, the time, whether it loops and whether it is music.

## Example

A player that plays a coin sound when it collects a coin, and a short tap sound when the player jumps. The cues are `AudioCue` assets set in the Inspector.

```csharp
using AngryKoala.Audio;
using AngryKoala.Services;
using UnityEngine;

public sealed class Player : MonoBehaviour
{
    [SerializeField] private AudioCue _coinCue;
    [SerializeField] private AudioCue _jumpCue;

    private IAudioService _audioService;

    private void Start()
    {
        _audioService = ServiceLocator.Get<IAudioService>();
    }

    public void Jump()
    {
        _audioService.Play(_jumpCue);
    }

    public void CollectCoin(Transform coin)
    {
        // The sound follows the coin until it has finished.
        _audioService.Play(_coinCue, coin);
    }
}
```

Music and channels:

```csharp
using AngryKoala.Audio;
using AngryKoala.Services;
using UnityEngine;

public sealed class MusicController : MonoBehaviour
{
    [SerializeField] private AudioCue _menuMusic;
    [SerializeField] private AudioCue _levelMusic;

    private IAudioService _audioService;

    private void Start()
    {
        _audioService = ServiceLocator.Get<IAudioService>();
        _audioService.PlayMusic(_menuMusic);
    }

    public void StartLevel()
    {
        _audioService.PlayMusic(_levelMusic, 2f);
    }

    public void SetMusicVolume(float volume)
    {
        _audioService.SetVolume(AudioChannel.Music, volume);
    }
}
```

### Saving volumes

The package does not save settings. Keep the volumes and mutes in the game's own settings store, and pass them to `SetVolume` and `SetMuted` once the service is found in `Start`. Changing a setting later calls the same two methods again.

```csharp
private void Start()
{
    _audioService = ServiceLocator.Get<IAudioService>();

    // Values read from the game's settings store.
    _audioService.SetVolume(AudioChannel.Music, settings.MusicVolume);
    _audioService.SetVolume(AudioChannel.Sfx, settings.SfxVolume);
    _audioService.SetMuted(AudioChannel.Master, settings.IsMuted);
}
```

`settings` above stands for your own settings object. The Data module's container is one place to keep it, but this page does not show its API.

## Rules

**Sound effects**

- `Play` returns an `AudioHandle`. `Play` returns `AudioHandle.None` when nothing plays: the cue has no clips, the service has no voice prefab, or the cue's Minimum Interval has not passed.
- A voice comes from the Pooling service, is parented under the `AudioService` while it plays, and returns to the pool when its clip ends or it is stopped.
- When the voice limit is reached, the oldest sound stops to make room for the new one.
- **Maximum Instances** stops the oldest copy of the same cue when a new play goes over the limit. Other cues are not affected.
- **Minimum Interval** drops a play that comes sooner than the interval after the previous play of that cue. The dropped play returns `AudioHandle.None`.
- `Play(cue, followTarget)` moves the voice with the target. If the target is destroyed, the voice keeps playing where it was.
- `Stop` with a fade lowers the volume and then stops the voice. `Stop(handle)` with no fade stops it at once.
- A stale handle, one whose sound has already ended or been stopped, does nothing. It cannot stop a later play that reuses the same voice.
- `StopAll` stops sound effects only. Music keeps playing.
- `Play(null)` and `PlayMusic(null)` throw `ArgumentNullException`.
- A cue with no clips logs a warning and plays nothing.

**Music**

- `PlayMusic` always plays on the Music channel, whatever the cue's channel is set to.
- Playing the cue that is already playing does nothing. It does not restart.
- Playing a different cue crossfades from the current track over `crossfadeSeconds`. A crossfade of zero switches at once.
- Switching back to a cue that is fading out fades it back in, without restarting it.
- `CurrentMusic` is null while the music is fading out or after `StopMusic`.
- A non-looping music track that finishes clears `CurrentMusic`.
- `StopMusic` with a fade fades the music out and then stops it.

**Channels**

- Each channel has a volume from 0 to 1, clamped, and a mute. The output volume of a voice is its cue's volume times its channel's volume times the Master volume. A muted channel is silent, and its volume is kept for when it is unmuted.
- Channel volumes are kept in memory only. They reset to full volume when the service is created.

**Pause**

- `Pause` sets `AudioListener.pause`. Sound effects and music pause, except cues with **Ignore Pause**, which keep playing. A UI click in a pause menu is a typical use.
- Fades wait while the service is paused. A stop with a fade while paused stops at once, so a paused game does not keep a fading sound.
- A sound started while paused starts when the game resumes. This is Unity's behaviour.
- A game that sets `AudioListener.pause` itself is also respected. The service does not fight it.
- If the `AudioService` is destroyed while it has paused the listener, it resumes the listener.

**Lifecycle**

- The service registers in `Awake` through `BaseService`. Resolve it in `Start` or later, with `ServiceLocator.Get<IAudioService>()`.
- The service finds the pool service the first time it plays, if it has not already.

## What it needs

- Unity 6000.3 or later.
- The Services module, `com.angrykoala.services` 2.0.0, and the Pooling module, `com.angrykoala.pooling` 2.0.0. Both must be listed in the project's `manifest.json`.
- Tests need `com.unity.test-framework`.

## Audio Inspector

Open it from **Angry Koala > Audio > Audio Inspector**. It works in Play Mode only. Outside Play Mode it asks you to enter Play Mode. If there is no `AudioService` in the scene, it says so.

It shows:

- **Pause**: the current state, with a Pause or Resume button.
- **Channels**: a volume slider and a Mute toggle for Master, Music and Sfx.
- **Music**: the current track, with a **Stop Music** button, and a table of the music voices.
- **Sound Effects**: the number of sound effects playing, a **Stop All** button, and a table of them. Each row shows the cue, the clip, the channel, the volume, the time and the loop flag.

## Cue preview

The `AudioCue` Inspector has a **Preview** button and a **Stop** button. Preview plays a clip from the cue with its volume and pitch variation, and works in Edit Mode and Play Mode. It does not need the service.

## Demo

The demo is in `Assets/Demo`, outside the package. Open `Assets/Demo/Scenes/AudioDemo.unity`. The tones are made by **Angry Koala > Audio > Demo > Generate Tones**, which writes `.wav` files to `Assets/Demo/Audio`. The cues are Click, Coin, Explosion, Hum, MusicA and MusicB. The scene has a button for each feature, channel sliders and a pause toggle.

## Tests

The module has Edit Mode tests in `Assets/Audio/Tests/Editor`. They cover cue picking, channel volumes and the voice prefab. It has Play Mode tests in `Assets/Audio/Tests/Runtime`. They cover sound effects, voice limits, music and pause. Run them from the Test Runner, Edit Mode first and then Play Mode.

The Play Mode tests need Unity audio to be enabled. When it is not, they are ignored and do not fail.
