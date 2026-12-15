using System;
using System.Windows;
using System.Windows.Controls;
using ReeldGame.Models;

namespace ReeldGame
{
    public partial class LevelSelect : UserControl
    {
        private LevelInfo _level;

        public LevelSelect()
        {
            InitializeComponent();

            LevelList.ItemsSource = LevelInfo.All;

            int index = FindSelectedIndex(GameSession.SelectedLevel);
            LevelList.SelectedIndex = index;

            _level = LevelInfo.All[index];
            GameSession.SelectedLevel = _level;
            UpdateLevelDetails();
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

        private void LevelList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LevelList.SelectedItem is LevelInfo level)
            {
                _level = level;
                GameSession.SelectedLevel = level;
                UpdateLevelDetails();
            }
        }

        private void UpdateLevelDetails()
        {
            LevelNameText.Text = _level.Name;
            LevelDescriptionText.Text = _level.Description;
            LevelEnemyText.Text =
                $"Враг: {_level.EnemyName} ({_level.EnemyMaxHp} HP, урон {_level.EnemyDamage}, скорость {_level.EnemySpeed:0.0})";
            SelectedCharacterText.Text = $"Выбранный герой: {GameSession.SelectedCharacter?.Name ?? CharacterInfo.Knight.Name}";
        }

        private void StartBattle_Click(object sender, RoutedEventArgs e)
        {
            CharacterInfo character = GameSession.SelectedCharacter ?? CharacterInfo.Knight;
            GameSession.SelectedCharacter = character;

            LevelInfo level = _level;

            while (true)
            {
                GameSession.SelectedLevel = level;
                _level = level;

                BattleWindow battleWindow = new BattleWindow(character, level)
                {
                    Owner = Window.GetWindow(this)
                };

                battleWindow.ShowDialog();

                LevelInfo? nextLevel = battleWindow.NextLevel;
                if (nextLevel is null)
                {
                    break;
                }

                level = nextLevel;
                LevelList.SelectedItem = nextLevel;
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.ChangeWindow(new CharacterSelect());
            }
        }
    }
}