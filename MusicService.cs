using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Media;

namespace ReeldGame
{
    /// <summary>
    /// Простая фоновая музыка: играет треки из Resources/Music по кругу,
    /// независимо от экранов. Настройки громкости/вкл-выкл сохраняются.
    /// </summary>
    internal static class MusicService
    {
        private static readonly MediaPlayer Player = new();
        private static readonly Random Rng = new();
        private static readonly List<string> Tracks = new();
        private static readonly string[] AudioExtensions = { ".mp3", ".wav", ".wma", ".m4a" };

        private static int _trackIndex;
        private static bool _isInitialized;
        private static bool _isEnabled = true;
        private static double _volume = 0.35;

        private static readonly string SettingsDirectory =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ReeldGame");
        private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "music-settings.json");

        public static bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                _isEnabled = value;
                if (!_isInitialized)
                {
                    return;
                }

                if (_isEnabled)
                {
                    ResumeOrPlay();
                }
                else
                {
                    Player.Pause();
                }

                SaveSettings();
            }
        }

        public static double Volume
        {
            get => _volume;
            set
            {
                _volume = Math.Clamp(value, 0.0, 1.0);
                Player.Volume = _volume;
                SaveSettings();
            }
        }

        public static void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;
            LoadSettings();
            LoadTracks();

            Player.Volume = _volume;
            Player.MediaEnded += (_, _) => PlayNext();

            if (_isEnabled)
            {
                PlayCurrentOrNext();
            }
        }

        private static void LoadTracks()
        {
            Tracks.Clear();

            string musicFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Music");
            if (!Directory.Exists(musicFolder))
            {
                return;
            }

            IEnumerable<string> files = Directory
                .EnumerateFiles(musicFolder)
                .Where(file => AudioExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                .OrderBy(Path.GetFileName);

            Tracks.AddRange(files);

            if (Tracks.Count > 0)
            {
                _trackIndex = Rng.Next(Tracks.Count);
            }
        }

        private static void PlayCurrentOrNext()
        {
            if (Tracks.Count == 0)
            {
                return;
            }

            if (_trackIndex < 0 || _trackIndex >= Tracks.Count)
            {
                _trackIndex = 0;
            }

            PlayTrack(_trackIndex);
        }

        private static void ResumeOrPlay()
        {
            if (Tracks.Count == 0)
            {
                return;
            }

            // Если трек уже открыт (были на паузе) — продолжаем с того же места.
            if (Player.Source is not null)
            {
                try
                {
                    Player.Play();
                    return;
                }
                catch
                {
                    // Если продолжить не удалось, откроем трек заново.
                }
            }

            PlayCurrentOrNext();
        }

        private static void PlayNext()
        {
            if (!_isEnabled || Tracks.Count == 0)
            {
                return;
            }

            _trackIndex = (_trackIndex + 1) % Tracks.Count;
            PlayTrack(_trackIndex);
        }

        private static void PlayTrack(int index)
        {
            if (!_isEnabled || Tracks.Count == 0)
            {
                return;
            }

            try
            {
                Player.Open(new Uri(Tracks[index], UriKind.Absolute));
                Player.Play();
            }
            catch
            {
                // Если файл не открылся, пробуем следующий.
                TryPlayNextOnError(index);
            }
        }

        private static void TryPlayNextOnError(int failedIndex)
        {
            if (Tracks.Count <= 1)
            {
                return;
            }

            int next = (failedIndex + 1) % Tracks.Count;
            if (next == failedIndex)
            {
                return;
            }

            _trackIndex = next;

            try
            {
                Player.Open(new Uri(Tracks[_trackIndex], UriKind.Absolute));
                Player.Play();
            }
            catch
            {
                // Оставляем музыку выключенной по факту ошибки, но не падаем.
            }
        }

        private static void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath))
                {
                    return;
                }

                string json = File.ReadAllText(SettingsPath);
                MusicSettings? settings = JsonSerializer.Deserialize<MusicSettings>(json);
                if (settings is null)
                {
                    return;
                }

                _isEnabled = settings.IsEnabled;
                _volume = Math.Clamp(settings.Volume, 0.0, 1.0);
            }
            catch
            {
                // Повреждённый файл настроек не должен ломать запуск.
            }
        }

        private static void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(SettingsDirectory);
                string json = JsonSerializer.Serialize(new MusicSettings
                {
                    IsEnabled = _isEnabled,
                    Volume = _volume
                });
                File.WriteAllText(SettingsPath, json);
            }
            catch
            {
                // Сохранение настроек не критично для игры.
            }
        }

        private sealed class MusicSettings
        {
            public bool IsEnabled { get; set; } = true;
            public double Volume { get; set; } = 0.35;
        }
    }
}
