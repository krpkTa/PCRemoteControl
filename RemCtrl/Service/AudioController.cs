using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RemCtrl.Service
{
    public static class AudioController
    {
        // Импорт функций Windows API (точно такие же как в работающем клиенте)
        [DllImport("user32.dll")]
        static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        const byte VK_VOLUME_MUTE = 0xAD;
        const byte VK_VOLUME_DOWN = 0xAE;
        const byte VK_VOLUME_UP = 0xAF;
        const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
        const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        const uint KEYEVENTF_KEYUP = 0x0002;

        private static int _currentVolume = 50;
        private static bool _isMuted = false;
        private static bool _isPlaying = true;
        private static bool _isSoundOn = true;

        public static void SetSoundState(bool isOn)
        {
            try
            {
                _isSoundOn = isOn;

                if (isOn)
                {
                    // Включить звук - снимаем mute
                    if (_isMuted)
                    {
                        ToggleMute();
                    }
                    // Увеличиваем громкость до нормального уровня
                    for (int i = 0; i < 3; i++) VolumeUp();
                }
                else
                {
                    // Выключить звук - включаем mute
                    if (!_isMuted)
                    {
                        ToggleMute();
                    }
                }
                Debug.WriteLine($"[AUDIO] Sound turned {(isOn ? "ON" : "OFF")}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUDIO] Error setting sound state: {ex.Message}");
            }
        }

        public static void PlayNext()
        {
            try
            {
                Debug.WriteLine($"[AUDIO] Sending NEXT_TRACK command...");

                // Простой и надежный метод - эмуляция нажатия клавиши
                keybd_event(VK_MEDIA_NEXT_TRACK, 0, KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
                keybd_event(VK_MEDIA_NEXT_TRACK, 0, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, UIntPtr.Zero);

                Debug.WriteLine($"[AUDIO] ✓ NEXT_TRACK command executed");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUDIO] Error playing next track: {ex.Message}");
            }
        }

        public static void SetVolume(int volume)
        {
            try
            {
                volume = Math.Clamp(volume, 0, 100);
                _currentVolume = volume;

                Debug.WriteLine($"[AUDIO] Setting volume to {volume}%");

                // Простая реализация - регулируем громкость шагами
                int targetSteps = volume / 10;
                int currentSteps = _currentVolume / 10;

                if (targetSteps > currentSteps)
                {
                    for (int i = 0; i < targetSteps - currentSteps; i++)
                    {
                        VolumeUp();
                    }
                }
                else if (targetSteps < currentSteps)
                {
                    for (int i = 0; i < currentSteps - targetSteps; i++)
                    {
                        VolumeDown();
                    }
                }

                Debug.WriteLine($"[AUDIO] Volume set to {volume}%");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUDIO] Error setting volume: {ex.Message}");
            }
        }

        public static void VolumeUp()
        {
            try
            {
                if (!_isSoundOn || _isMuted)
                {
                    Debug.WriteLine($"[AUDIO] Sound is off, cannot adjust volume");
                    return;
                }

                _currentVolume = Math.Min(100, _currentVolume + 5);

                Debug.WriteLine($"[AUDIO] Increasing volume to {_currentVolume}%");

                // Простая и надежная эмуляция нажатия клавиши Volume Up
                keybd_event(VK_VOLUME_UP, 0, KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
                keybd_event(VK_VOLUME_UP, 0, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, UIntPtr.Zero);

                Debug.WriteLine($"[AUDIO] ✓ Volume increased to {_currentVolume}%");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUDIO] Error increasing volume: {ex.Message}");
            }
        }

        public static void VolumeDown()
        {
            try
            {
                if (!_isSoundOn || _isMuted)
                {
                    Debug.WriteLine($"[AUDIO] Sound is off, cannot adjust volume");
                    return;
                }

                _currentVolume = Math.Max(0, _currentVolume - 5);

                Debug.WriteLine($"[AUDIO] Decreasing volume to {_currentVolume}%");

                // Простая и надежная эмуляция нажатия клавиши Volume Down
                keybd_event(VK_VOLUME_DOWN, 0, KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
                keybd_event(VK_VOLUME_DOWN, 0, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, UIntPtr.Zero);

                Debug.WriteLine($"[AUDIO] ✓ Volume decreased to {_currentVolume}%");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUDIO] Error decreasing volume: {ex.Message}");
            }
        }

        public static void SetPlayState(bool isPlaying)
        {
            try
            {
                _isPlaying = isPlaying;

                Debug.WriteLine($"[AUDIO] Setting play state to: {(isPlaying ? "PLAYING" : "PAUSED")}");

                // Простая эмуляция нажатия клавиши Play/Pause
                keybd_event(VK_MEDIA_PLAY_PAUSE, 0, KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
                keybd_event(VK_MEDIA_PLAY_PAUSE, 0, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, UIntPtr.Zero);

                Debug.WriteLine($"[AUDIO] ✓ Play/Pause command executed");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUDIO] Error setting play state: {ex.Message}");
            }
        }

        public static void SetMuteState(bool isMuted)
        {
            try
            {
                if (_isMuted != isMuted)
                {
                    ToggleMute();
                }
                Debug.WriteLine($"[AUDIO] Mute state set to: {(isMuted ? "MUTED" : "UNMUTED")}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUDIO] Error setting mute state: {ex.Message}");
            }
        }

        private static void ToggleMute()
        {
            try
            {
                Debug.WriteLine($"[AUDIO] Toggling mute...");

                // Простая эмуляция нажатия клавиши Mute
                keybd_event(VK_VOLUME_MUTE, 0, KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
                keybd_event(VK_VOLUME_MUTE, 0, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, UIntPtr.Zero);

                _isMuted = !_isMuted;
                Debug.WriteLine($"[AUDIO] ✓ Mute toggled to: {_isMuted}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUDIO] Error toggling mute: {ex.Message}");
            }
        }

        public static int GetCurrentVolume() => _currentVolume;
        public static bool IsMuted() => _isMuted;
        public static bool IsPlaying() => _isPlaying;
        public static bool IsSoundOn() => _isSoundOn;
    }
}