using System.Windows;
using System.Windows.Controls;
using ReeldGame.Models;

namespace ReeldGame
{
    public partial class CharacterSelect : UserControl
    {
        public CharacterSelect()
        {
            InitializeComponent();
        }

        private void Select_Click(object sender, RoutedEventArgs e)
        {
            GameSession.SelectedCharacter = new Knight();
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
