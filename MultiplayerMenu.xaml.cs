using System;
using System.Windows;
using System.Windows.Controls;
using ReeldGame.Models;
using ReeldGame.Networking;

namespace ReeldGame
{
    public partial class MultiplayerMenu : UserControl
    {
        public MultiplayerMenu()
        {
            InitializeComponent();

            CharacterBox.ItemsSource = CharacterInfo.All;
            CharacterBox.DisplayMemberPath = nameof(CharacterInfo.Name);

            int characterIndex = FindCharacterIndex(GameSession.SelectedCharacter);
            CharacterBox.SelectedIndex = characterIndex;
            GameSession.SelectedCharacter = CharacterInfo.All[characterIndex];

            LevelBox.ItemsSource = LevelInfo.All;
            LevelBox.DisplayMemberPath = nameof(LevelInfo.Name);

            int index = FindSelectedIndex(GameSession.SelectedLevel);
            LevelBox.SelectedIndex = index;
            GameSession.SelectedLevel = LevelInfo.All[index];

            UpdateCharacterHint();
        }

        private static int FindCharacterIndex(CharacterInfo? selected)
        {
            if (selected is null)
            {
                return 0;
            }

            for (int i = 0; i < CharacterInfo.All.Count; i++)
            {
                if (string.Equals(CharacterInfo.All[i].Id, selected.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return 0;
        }

        private static int FindSelectedIndex(LevelInfo? selected)
        {
            if (selected is null)
            {
                return 0;
            }

            for (int i = 0; i < LevelInfo.All.Count; i++)
            {
                if (string.Equals(LevelInfo.All[i].Id, selected.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return 0;
        }

        private LevelInfo SelectedLevel =>
            LevelBox.SelectedItem as LevelInfo ?? LevelInfo.ForestAmbush;

        private CharacterInfo SelectedCharacter =>
            CharacterBox.SelectedItem as CharacterInfo ?? GameSession.SelectedCharacter ?? CharacterInfo.Knight;

        private void CharacterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CharacterBox.SelectedItem is CharacterInfo character)
            {
                GameSession.SelectedCharacter = character;
                UpdateCharacterHint();
            }
        }

        private void UpdateCharacterHint()
        {
            CharacterInfo character = SelectedCharacter;
            CharacterHint.Text = $"{character.Description} {character.StatsText}";
        }

        private void LevelBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LevelBox.SelectedItem is LevelInfo level)
            {
                GameSession.SelectedLevel = level;
            }
        }

        private void Host_Click(object sender, RoutedEventArgs e)
        {
            string name = GetPlayerName();
            CharacterInfo character = SelectedCharacter;
            GameSession.SelectedCharacter = character;

            var host = new MultiplayerHost(name, character);

            try
            {
                host.Start();
            }
            catch (Exception ex)
            {
                host.Dispose();
                StatusText.Text = "Не удалось запустить игру: " + ex.Message;
                return;
            }

            LevelInfo level = SelectedLevel;
            GameSession.SelectedLevel = level;
            NavigateTo(new MultiplayerLobby(host, level));
        }

        private async void Join_Click(object sender, RoutedEventArgs e)
        {
            string name = GetPlayerName();
            string ip = IpBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(ip))
            {
                ip = "127.0.0.1";
            }

            SetButtonsEnabled(false);
            StatusText.Text = "Подключение...";

            CharacterInfo character = SelectedCharacter;
            GameSession.SelectedCharacter = character;

            var client = new MultiplayerClient(name, character);

            try
            {
                await client.ConnectAsync(ip, MultiplayerHost.Port);
            }
            catch (Exception ex)
            {
                client.Dispose();
                StatusText.Text = "Не удалось подключиться: " + ex.Message;
                SetButtonsEnabled(true);
                return;
            }

            NavigateTo(new MultiplayerLobby(client, SelectedLevel));
        }

        private void UseWindowsNameCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            bool useWindowsName = UseWindowsNameCheckBox.IsChecked == true;

            if (useWindowsName)
            {
                NameBox.Text = Environment.UserName;
            }

            NameBox.IsEnabled = !useWindowsName;
        }

        private string GetPlayerName()
        {
            string name = NameBox.Text.Trim();
            return string.IsNullOrWhiteSpace(name) ? "Игрок" : name;
        }

        private void SetButtonsEnabled(bool enabled)
        {
            HostButton.IsEnabled = enabled;
            JoinButton.IsEnabled = enabled;
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo(new SelectTypeGame());
        }

        private void NavigateTo(UserControl control)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.ChangeWindow(control);
            }
        }
    }
}