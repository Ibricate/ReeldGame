using System.Windows;
using ReeldGame.Models;

namespace ReeldGame
{
    public partial class VictoryWindow : Window
    {
        public VictoryWindow(LevelInfo level, LevelInfo? nextLevel)
        {
            InitializeComponent();

            LevelText.Text = $"Уровень «{level.Name}» пройден.";

            NextText.Text = nextLevel is null
                ? "Все доступные уровни пройдены!"
                : $"Следующий уровень: «{nextLevel.Name}»";
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
