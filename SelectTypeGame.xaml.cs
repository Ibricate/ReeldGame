using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ReeldGame
{
    /// <summary>
    /// Interaction logic for SelectTypeGame.xaml
    /// </summary>
    public partial class SelectTypeGame : UserControl
    {
        public SelectTypeGame()
        {
            InitializeComponent();
        }

        private void SinglePlayerButton_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.ChangeWindow(new CharacterSelect());
            }
        }
        private void MultiPlayerButton_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.ChangeWindow(new MultiplayerMenu());
            }
        }
    }
}
