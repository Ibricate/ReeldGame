using System;
using System.Windows;
using System.Windows.Controls;

namespace ReeldGame
{
    public partial class Settings : UserControl
    {
        private bool _isLoading;

        public Settings()
        {
            InitializeComponent();
            LoadFromService();
        }

        private void LoadFromService()
        {
            _isLoading = true;

            MusicEnabledCheckBox.IsChecked = MusicService.IsEnabled;
            VolumeSlider.Value = Math.Round(MusicService.Volume * 100);
            UpdateVolumeText();

            _isLoading = false;
        }

        private void MusicEnabledCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoading)
            {
                return;
            }

            MusicService.IsEnabled = MusicEnabledCheckBox.IsChecked == true;
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            UpdateVolumeText();

            if (_isLoading)
            {
                return;
            }

            MusicService.Volume = VolumeSlider.Value / 100.0;
        }

        private void UpdateVolumeText()
        {
            if (VolumeValueText is null)
            {
                return;
            }

            VolumeValueText.Text = $"{(int)Math.Round(VolumeSlider.Value)}%";
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.ChangeWindow(new MainMenu());
            }
        }
    }
}
