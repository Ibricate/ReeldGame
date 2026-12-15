using System;
using System.Windows;
using System.Windows.Controls;
using ReeldGame.Models;

namespace ReeldGame
{
    public partial class CharacterSelect : UserControl
    {
        private CharacterInfo _character = CharacterInfo.Knight;

        public CharacterSelect()
        {
            InitializeComponent();

            CharacterList.ItemsSource = CharacterInfo.All;

            int index = FindSelectedIndex(GameSession.SelectedCharacter);
            CharacterList.SelectedIndex = index;

            _character = CharacterInfo.All[index];
            GameSession.SelectedCharacter = _character;
            UpdateDetails();
        }

        private static int FindSelectedIndex(CharacterInfo? selected)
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

        private void CharacterList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CharacterList.SelectedItem is CharacterInfo character)
            {
                _character = character;
                GameSession.SelectedCharacter = character;
                UpdateDetails();
            }
        }

        private void UpdateDetails()
        {
            CharacterColor.Fill = _character.Brush;
            CharacterNameText.Text = _character.Name;
            CharacterDescriptionText.Text = _character.Description;
            CharacterStatsText.Text = _character.StatsText;
        }

        private void Select_Click(object sender, RoutedEventArgs e)
        {
            GameSession.SelectedCharacter = _character;
            NavigateTo(new LevelSelect());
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
