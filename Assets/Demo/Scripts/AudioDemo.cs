using AngryKoala.Services;
using UnityEngine;
using UnityEngine.UI;

namespace AngryKoala.Audio.Demo
{
    public sealed class AudioDemo : MonoBehaviour
    {
        [SerializeField] private AudioCue _clickCue;
        [SerializeField] private AudioCue _coinCue;
        [SerializeField] private AudioCue _explosionCue;
        [SerializeField] private AudioCue _humCue;
        [SerializeField] private AudioCue _musicACue;
        [SerializeField] private AudioCue _musicBCue;

        [SerializeField] private Transform _listenerTransform;
        [SerializeField] private Transform _humTarget;

        [SerializeField] private Button _clickButton;
        [SerializeField] private Button _coinButton;
        [SerializeField] private Button _explosionButton;
        [SerializeField] private Button _humButton;
        [SerializeField] private Button _musicAButton;
        [SerializeField] private Button _musicBButton;
        [SerializeField] private Button _stopMusicButton;
        [SerializeField] private Button _stopAllButton;
        [SerializeField] private Button _pauseButton;
        [SerializeField] private Text _pauseButtonLabel;

        [SerializeField] private Slider _masterSlider;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Slider _sfxSlider;
        [SerializeField] private Toggle _masterMuteToggle;
        [SerializeField] private Toggle _musicMuteToggle;
        [SerializeField] private Toggle _sfxMuteToggle;

        private IAudioService _audioService;

        private AudioHandle _humHandle;
        private bool _paused;

        private const float _explosionRadius = 6f;
        private const float _humFadeSeconds = 0.3f;
        private const float _musicCrossfadeSeconds = 1.5f;
        private const float _musicStopFadeSeconds = 1f;
        private const float _stopAllFadeSeconds = 0.3f;
        private const string _pauseLabel = "Pause";
        private const string _resumeLabel = "Resume";

        private void Start()
        {
            _audioService = ServiceLocator.Get<IAudioService>();

            InitializeChannel(AudioChannel.Master, _masterSlider, _masterMuteToggle);
            InitializeChannel(AudioChannel.Music, _musicSlider, _musicMuteToggle);
            InitializeChannel(AudioChannel.Sfx, _sfxSlider, _sfxMuteToggle);

            _clickButton.onClick.AddListener(OnClickPressed);
            _coinButton.onClick.AddListener(OnCoinPressed);
            _explosionButton.onClick.AddListener(OnExplosionPressed);
            _humButton.onClick.AddListener(OnHumPressed);
            _musicAButton.onClick.AddListener(OnMusicAPressed);
            _musicBButton.onClick.AddListener(OnMusicBPressed);
            _stopMusicButton.onClick.AddListener(OnStopMusicPressed);
            _stopAllButton.onClick.AddListener(OnStopAllPressed);
            _pauseButton.onClick.AddListener(OnPausePressed);

            _masterSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
            _musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            _sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
            _masterMuteToggle.onValueChanged.AddListener(OnMasterMuteChanged);
            _musicMuteToggle.onValueChanged.AddListener(OnMusicMuteChanged);
            _sfxMuteToggle.onValueChanged.AddListener(OnSfxMuteChanged);

            _pauseButtonLabel.text = _pauseLabel;
        }

        private void InitializeChannel(AudioChannel channel, Slider slider, Toggle muteToggle)
        {
            slider.SetValueWithoutNotify(_audioService.GetVolume(channel));
            muteToggle.SetIsOnWithoutNotify(_audioService.IsMuted(channel));
        }

        private void OnClickPressed()
        {
            _audioService.Play(_clickCue);
        }

        private void OnCoinPressed()
        {
            _audioService.Play(_coinCue);
        }

        private void OnExplosionPressed()
        {
            Vector3 position = _listenerTransform.position + Random.insideUnitSphere * _explosionRadius;
            _audioService.Play(_explosionCue, position);
        }

        private void OnHumPressed()
        {
            if (_audioService.IsPlaying(_humHandle))
            {
                _audioService.Stop(_humHandle, _humFadeSeconds);
                return;
            }

            _humHandle = _audioService.Play(_humCue, _humTarget);
        }

        private void OnMusicAPressed()
        {
            _audioService.PlayMusic(_musicACue, _musicCrossfadeSeconds);
        }

        private void OnMusicBPressed()
        {
            _audioService.PlayMusic(_musicBCue, _musicCrossfadeSeconds);
        }

        private void OnStopMusicPressed()
        {
            _audioService.StopMusic(_musicStopFadeSeconds);
        }

        private void OnStopAllPressed()
        {
            _audioService.StopAll(_stopAllFadeSeconds);
        }

        private void OnPausePressed()
        {
            _paused = !_paused;

            if (_paused)
            {
                _audioService.Pause();
            }
            else
            {
                _audioService.Resume();
            }

            _pauseButtonLabel.text = _paused ? _resumeLabel : _pauseLabel;
        }

        private void OnMasterVolumeChanged(float volume) => _audioService.SetVolume(AudioChannel.Master, volume);
        private void OnMusicVolumeChanged(float volume) => _audioService.SetVolume(AudioChannel.Music, volume);
        private void OnSfxVolumeChanged(float volume) => _audioService.SetVolume(AudioChannel.Sfx, volume);

        private void OnMasterMuteChanged(bool muted) => _audioService.SetMuted(AudioChannel.Master, muted);
        private void OnMusicMuteChanged(bool muted) => _audioService.SetMuted(AudioChannel.Music, muted);
        private void OnSfxMuteChanged(bool muted) => _audioService.SetMuted(AudioChannel.Sfx, muted);

        private void OnDestroy()
        {
            _clickButton.onClick.RemoveListener(OnClickPressed);
            _coinButton.onClick.RemoveListener(OnCoinPressed);
            _explosionButton.onClick.RemoveListener(OnExplosionPressed);
            _humButton.onClick.RemoveListener(OnHumPressed);
            _musicAButton.onClick.RemoveListener(OnMusicAPressed);
            _musicBButton.onClick.RemoveListener(OnMusicBPressed);
            _stopMusicButton.onClick.RemoveListener(OnStopMusicPressed);
            _stopAllButton.onClick.RemoveListener(OnStopAllPressed);
            _pauseButton.onClick.RemoveListener(OnPausePressed);

            _masterSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);
            _musicSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
            _sfxSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);
            _masterMuteToggle.onValueChanged.RemoveListener(OnMasterMuteChanged);
            _musicMuteToggle.onValueChanged.RemoveListener(OnMusicMuteChanged);
            _sfxMuteToggle.onValueChanged.RemoveListener(OnSfxMuteChanged);
        }
    }
}
