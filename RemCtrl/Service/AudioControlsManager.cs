using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using RemCtrl.Service;

namespace RemCtrl.Service
{
    public class AudioControlsManager
    {
        private readonly Button _soundToggleButton;
        private readonly Button _nextAudioButton;
        private readonly Button _volumeUpButton;
        private readonly Button _volumeDownButton;
        private readonly Button _playPauseButton;

        // Состояния
        private bool _isSoundOn = true;
        private bool _isPlaying = true;
        private bool _isMuted = false;
        private int _volumeLevel = 50;

        public AudioControlsManager(
            Button soundToggleButton,
            Button nextAudioButton,
            Button volumeUpButton,
            Button volumeDownButton,
            Button playPauseButton
            )
        {
            _soundToggleButton = soundToggleButton;
            _nextAudioButton = nextAudioButton;
            _volumeUpButton = volumeUpButton;
            _volumeDownButton = volumeDownButton;
            _playPauseButton = playPauseButton;

            InitializeButtons();
            SubscribeToEvents();
            UpdateButtonStates();
        }

        private void InitializeButtons()
        {
            UpdateButtonStates();
        }

        private void SubscribeToEvents()
        {
            _soundToggleButton.Clicked += OnSoundToggleClicked;
            _nextAudioButton.Clicked += OnNextAudioClicked;
            _volumeUpButton.Clicked += OnVolumeUpClicked;
            _volumeDownButton.Clicked += OnVolumeDownClicked;
            _playPauseButton.Clicked += OnPlayPauseClicked;
        }

        private async void OnSoundToggleClicked(object sender, EventArgs e)
        {
            _isSoundOn = !_isSoundOn;
            UpdateButtonStates();

            // Отправляем команду на сервер
            await Client.SendCommand($"AUDIO_SOUND_TOGGLE:{_isSoundOn}");
            Debug.WriteLine($"Sent AUDIO_SOUND_TOGGLE:{_isSoundOn}");
        }

        private async void OnNextAudioClicked(object sender, EventArgs e)
        {
            // Отправляем команду на сервер
            await Client.SendCommand("AUDIO_NEXT");
            Debug.WriteLine("Sent AUDIO_NEXT command");
        }

        private async void OnVolumeUpClicked(object sender, EventArgs e)
        {
            if (_volumeLevel < 100)
            {
                _volumeLevel = Math.Min(100, _volumeLevel + 10);
                UpdateButtonStates();

                // Отправляем команду на сервер
                await Client.SendCommand("AUDIO_VOLUME_UP");
                Debug.WriteLine("Sent AUDIO_VOLUME_UP command");
            }
        }

        private async void OnVolumeDownClicked(object sender, EventArgs e)
        {
            if (_volumeLevel > 0)
            {
                _volumeLevel = Math.Max(0, _volumeLevel - 10);
                UpdateButtonStates();

                // Отправляем команду на сервер
                await Client.SendCommand("AUDIO_VOLUME_DOWN");
                Debug.WriteLine("Sent AUDIO_VOLUME_DOWN command");
            }
        }

        private async void OnPlayPauseClicked(object sender, EventArgs e)
        {
            _isPlaying = !_isPlaying;
            UpdateButtonStates();

            // Отправляем команду на сервер
            await Client.SendCommand($"AUDIO_PLAY_PAUSE:{_isPlaying}");
            Debug.WriteLine($"Sent AUDIO_PLAY_PAUSE:{_isPlaying}");
        }

        private async void OnMuteClicked(object sender, EventArgs e)
        {
            _isMuted = !_isMuted;
            UpdateButtonStates();

            // Отправляем команду на сервер
            await Client.SendCommand($"AUDIO_MUTE_TOGGLE:{_isMuted}");
            Debug.WriteLine($"Sent AUDIO_MUTE_TOGGLE:{_isMuted}");
        }

        // Метод для обработки ответов от сервера
        public void HandleServerResponse(string response)
        {
            try
            {
                if (response.StartsWith("AUDIO_VOLUME_CHANGED:"))
                {
                    if (int.TryParse(response.Split(':')[1], out int volume))
                    {
                        _volumeLevel = volume;
                        UpdateButtonStates();
                        Debug.WriteLine($"Volume updated from server: {volume}");
                    }
                }
                else if (response.StartsWith("AUDIO_PLAY_STATE:"))
                {
                    if (bool.TryParse(response.Split(':')[1], out bool playing))
                    {
                        _isPlaying = playing;
                        UpdateButtonStates();
                        Debug.WriteLine($"Play state updated from server: {playing}");
                    }
                }
                else if (response.StartsWith("AUDIO_MUTE_STATE:"))
                {
                    if (bool.TryParse(response.Split(':')[1], out bool muted))
                    {
                        _isMuted = muted;
                        UpdateButtonStates();
                        Debug.WriteLine($"Mute state updated from server: {muted}");
                    }
                }
                else if (response.StartsWith("AUDIO_SOUND_TOGGLED:"))
                {
                    if (bool.TryParse(response.Split(':')[1], out bool soundOn))
                    {
                        _isSoundOn = soundOn;
                        UpdateButtonStates();
                        Debug.WriteLine($"Sound state updated from server: {soundOn}");
                    }
                }
                else if (response == "AUDIO_NEXT_EXECUTED")
                {
                    Debug.WriteLine("Next track executed on server");
                }
                else if (response.StartsWith("AUDIO_VOLUME_SET:"))
                {
                    if (int.TryParse(response.Split(':')[1], out int volume))
                    {
                        _volumeLevel = volume;
                        UpdateButtonStates();
                        Debug.WriteLine($"Volume set from server: {volume}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error handling server response: {ex.Message}");
            }
        }

        private void UpdateButtonStates()
        {
            _soundToggleButton.Text = _isSoundOn ? "🔊 Sound On" : "🔇 Sound Off";
            _playPauseButton.Text = _isPlaying ? "⏸️ Pause" : "▶️ Play";

            _volumeUpButton.IsEnabled = _isSoundOn && !_isMuted && _volumeLevel < 100;
            _volumeDownButton.IsEnabled = _isSoundOn && !_isMuted && _volumeLevel > 0;

            UpdateButtonVisualState(_volumeUpButton);
            UpdateButtonVisualState(_volumeDownButton);
        }

        private void UpdateButtonVisualState(Button button)
        {
            if (!button.IsEnabled)
            {
                button.BackgroundColor = Color.FromArgb("#666666");
                button.Opacity = 0.5;
            }
            else
            {
                button.BackgroundColor = Color.FromArgb("#8B5CF6");
                button.Opacity = 1.0;
            }
        }

        public void Dispose()
        {
            _soundToggleButton.Clicked -= OnSoundToggleClicked;
            _nextAudioButton.Clicked -= OnNextAudioClicked;
            _volumeUpButton.Clicked -= OnVolumeUpClicked;
            _volumeDownButton.Clicked -= OnVolumeDownClicked;
            _playPauseButton.Clicked -= OnPlayPauseClicked;
        }
    }
}