using System.Windows;
using System.Windows.Controls;
using ReeldGame.Models;

namespace ReeldGame
{
    public partial class LevelSelect : UserControl
    {
        private readonly LevelInfo _level = LevelInfo.ForestAmbush;

        public LevelSelect()
        {
            InitializeComponent();
            GameSession.SelectedLevel = _level;
            SelectedCharacterText.Text = $"Выбранный герой: {GameSession.SelectedCharacter?.Type ?? "Рыцарь"}";
        }

        private void StartBattle_Click(object sender, RoutedEventArgs e)
        {
            Knight knight = GameSession.SelectedCharacter ?? new Knight();
            GameSession.SelectedCharacter = knight;

            BattleWindow battleWindow = new BattleWindow(knight, _level)
            {
                Owner = Window.GetWindow(this)
            };

            battleWindow.ShowDialog();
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
