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
        }

        private void Host_Click(object sender, RoutedEventArgs e)
        {
            string name = GetPlayerName();
            var host = new MultiplayerHost(name);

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

            NavigateTo(new MultiplayerLobby(host, LevelInfo.ForestAmbush));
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

            var client = new MultiplayerClient(name);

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

            NavigateTo(new MultiplayerLobby(client, LevelInfo.ForestAmbush));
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
