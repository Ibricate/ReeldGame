using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ReeldGame.Models;

namespace ReeldGame
{
    public partial class BattleWindow : Window
    {
        private const double PlayerSize = 32;
        private const double EnemySize = 32;
        private const double MoveSpeed = 4.5;
        private const double AttackRange = 54;
        private const double EnemySpeed = 2.0;
        private const double EnemyStopDistance = 40;

        private readonly Knight _knight;
        private readonly LevelInfo _level;
        private readonly Enemy _enemy;
        private readonly HashSet<Key> _pressedKeys = new();
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };

        private double _playerX;
        private double _playerY;
        private double _enemyX;
        private double _enemyY;
        private bool _victory;
        private bool _autoFighting;

        private Random rnd = new Random();

        public BattleWindow(Knight knight, LevelInfo level)
        {
            InitializeComponent();

            _knight = knight;
            _level = level;
            _enemy = new Enemy(level.EnemyName, level.EnemyMaxHp, 20);

            UpdateHud();

            Loaded += BattleWindow_Loaded;
            Closed += (_, _) => _timer.Stop();
        }

        private async void BattleWindow_Loaded(object sender, RoutedEventArgs e)
        {
            double width = Arena.ActualWidth;
            double height = Arena.ActualHeight;

            // Персонаж "выходит" слева.
            _playerX = -PlayerSize;
            _playerY = height / 2 - PlayerSize / 2;
            _enemyX = Math.Max(100, width - 130);
            _enemyY = height / 2 - EnemySize / 2;

            UpdatePositions();
            StatusText.Text = "Герой выходит...";

            await Task.Delay(150);

            while (_playerX < 60 && IsLoaded)
            {
                _playerX = Math.Min(60, _playerX + 5);
                UpdatePositions();
                await Task.Delay(16);
            }

            if (!IsLoaded)
            {
                return;
            }

            StatusText.Text = "Подойдите к врагу и нажмите Space";
            _timer.Tick += GameLoop;
            _timer.Start();
            Arena.Focus();
            Keyboard.Focus(Arena);
        }

        private void GameLoop(object? sender, EventArgs e)
        {
            if (_victory)
            {
                return;
            }

            UpdateEnemyMovement();

            if (_autoFighting)
            {
                return;
            }

            double dx = 0;
            double dy = 0;

            if (_pressedKeys.Contains(Key.A) || _pressedKeys.Contains(Key.Left))
            {
                dx -= MoveSpeed;
            }
            if (_pressedKeys.Contains(Key.D) || _pressedKeys.Contains(Key.Right))
            {
                dx += MoveSpeed;
            }
            if (_pressedKeys.Contains(Key.W) || _pressedKeys.Contains(Key.Up))
            {
                dy -= MoveSpeed;
            }
            if (_pressedKeys.Contains(Key.S) || _pressedKeys.Contains(Key.Down))
            {
                dy += MoveSpeed;
            }

            if (dx == 0 && dy == 0)
            {
                return;
            }

            if (dx != 0 && dy != 0)
            {
                dx *= 0.707;
                dy *= 0.707;
            }

            _playerX += dx;
            _playerY += dy;
            ClampPlayer();
            UpdatePositions();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space)
            {
                TryAttack();
                e.Handled = true;
                return;
            }

            if (IsMovementKey(e.Key))
            {
                _pressedKeys.Add(e.Key);
                e.Handled = true;
            }
        }

        private void Window_KeyUp(object sender, KeyEventArgs e)
        {
            if (IsMovementKey(e.Key))
            {
                _pressedKeys.Remove(e.Key);
                e.Handled = true;
            }
        }

        private static bool IsMovementKey(Key key)
        {
            return key is Key.W or Key.A or Key.S or Key.D
                or Key.Up or Key.Down or Key.Left or Key.Right;
        }

        private void Arena_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Arena.Focus();
        }

        private void UpdatePositions()
        {
            Canvas.SetLeft(PlayerSquare, _playerX);
            Canvas.SetTop(PlayerSquare, _playerY);
            Canvas.SetLeft(EnemySquare, _enemyX);
            Canvas.SetTop(EnemySquare, _enemyY);
        }

        private void ClampPlayer()
        {
            _playerX = Math.Clamp(_playerX, 0, Math.Max(0, Arena.ActualWidth - PlayerSize));
            _playerY = Math.Clamp(_playerY, 0, Math.Max(0, Arena.ActualHeight - PlayerSize));
        }

        // Враг не стоит на месте: он преследует героя, но останавливается на дистанции удара.
        private void UpdateEnemyMovement()
        {
            if (!_enemy.IsAlive || !_knight.IsAlive)
            {
                return;
            }

            double dx = (_playerX + PlayerSize / 2) - (_enemyX + EnemySize / 2);
            double dy = (_playerY + PlayerSize / 2) - (_enemyY + EnemySize / 2);
            double distance = Math.Sqrt(dx * dx + dy * dy);

            if (distance <= EnemyStopDistance || distance == 0)
            {
                return;
            }

            double step = Math.Min(EnemySpeed, distance - EnemyStopDistance);
            _enemyX += dx / distance * step;
            _enemyY += dy / distance * step;
            ClampEnemy();
            UpdatePositions();
        }

        private void ClampEnemy()
        {
            _enemyX = Math.Clamp(_enemyX, 0, Math.Max(0, Arena.ActualWidth - EnemySize));
            _enemyY = Math.Clamp(_enemyY, 0, Math.Max(0, Arena.ActualHeight - EnemySize));
        }

        private double DistanceToEnemy()
        {
            double dx = (_playerX + PlayerSize / 2) - (_enemyX + EnemySize / 2);
            double dy = (_playerY + PlayerSize / 2) - (_enemyY + EnemySize / 2);
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private void TryAttack()
        {
            if (_victory || !_enemy.IsAlive)
            {
                return;
            }

            if (DistanceToEnemy() > AttackRange)
            {
                StatusText.Text = "Слишком далеко — подойдите к врагу";
                return;
            }

            _enemy.TakeDamage(_knight.LightDamage);
            _knight.TakeDamage(rnd.Next(10,_enemy.BaseDamage));
            UpdateHud();

            if (_enemy.IsAlive)
            {
                StatusText.Text = $"Удар! У врага осталось {_enemy.CurrentHp} HP";
            }
            else
            {
                KillEnemy();
            }
            if (!_knight.IsAlive)
            { 
                KillPlayer();
            }
        }

        private void KillEnemy()
        {
            _victory = true;
            _pressedKeys.Clear();
            EnemySquare.Fill = Brushes.Gray;
            EnemySquare.Opacity = 0.35;
            StatusText.Text = $"Победа! {_enemy.Type} убит";
        }

        private void KillPlayer()
        {
            _victory = false;
            _pressedKeys.Clear();
            PlayerSquare.Fill = Brushes.Gray;
            PlayerSquare.Opacity = 0.35;
            StatusText.Text = $"Вы проиграли! {_enemy.Type} вас убил";
        }

        private async void AutoFight_Click(object sender, RoutedEventArgs e)
        {
            if (_victory || _autoFighting)
            {
                return;
            }

            _autoFighting = true;
            _pressedKeys.Clear();
            Arena.Focus();

            StatusText.Text = "Авто-бой: герой идёт к врагу...";

            while (!_victory && DistanceToEnemy() > AttackRange - 6)
            {
                MovePlayerTowardsEnemy(3.5);
                await Task.Delay(16);
            }

            while (!_victory && _enemy.IsAlive)
            {
                TryAttack();
                await Task.Delay(350);
            }

            _autoFighting = false;
            Arena.Focus();
        }

        private void MovePlayerTowardsEnemy(double step)
        {
            double targetX = _enemyX - PlayerSize - 2;
            double targetY = _enemyY + (EnemySize - PlayerSize) / 2;

            double dx = targetX - _playerX;
            double dy = targetY - _playerY;
            double length = Math.Sqrt(dx * dx + dy * dy);

            if (length <= step)
            {
                _playerX = targetX;
                _playerY = targetY;
            }
            else
            {
                _playerX += dx / length * step;
                _playerY += dy / length * step;
            }

            ClampPlayer();
            UpdatePositions();
        }

        private void UpdateHud()
        {
            PlayerHpText.Text = $"Игрок: {_knight.CurrentHp}/{_knight.MaxHp} HP";
            EnemyHpText.Text = $"{_enemy.Type}: {_enemy.CurrentHp}/{_enemy.MaxHp} HP";
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
