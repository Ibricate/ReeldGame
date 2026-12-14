using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using ReeldGame.Models;

namespace ReeldGame
{
    public partial class BattleWindow : Window
    {
        private const double PlayerSize = 32;
        private const double EnemySize = 32;
        private const double PickupSize = 12;
        private const double MoveSpeed = 4.5;
        private const double AttackRange = 54;
        private const double EnemyStopDistance = 40;
        private const int EnemyAttackCooldownMs = 800;
        private const int PlayerAttackCooldownMs = 500;

        private sealed class HealthPickup
        {
            public HealthPickup(Rectangle shape, Rect rect)
            {
                Shape = shape;
                Rect = rect;
            }

            public Rectangle Shape { get; }
            public Rect Rect { get; }
            public bool Active { get; set; } = true;
        }

        private readonly CharacterInfo _character;
        private readonly PlayerCharacter _player;
        private readonly LevelInfo _level;
        private readonly Enemy _enemy;
        private readonly HashSet<Key> _pressedKeys = new();
        private readonly List<Rect> _obstacleRects = new();
        private readonly List<HealthPickup> _healthPickups = new();
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };

        private double _playerX;
        private double _playerY;
        private double _enemyX;
        private double _enemyY;
        private bool _victory;
        private bool _defeat;
        private DateTime _lastEnemyAttackAt = DateTime.MinValue;
        private DateTime _lastPlayerAttackAt = DateTime.MinValue;

        private Random rnd = new Random();

        public LevelInfo? NextLevel { get; private set; }

        public BattleWindow(CharacterInfo character, LevelInfo level)
        {
            InitializeComponent();

            _character = character;
            _player = character.CreateUnit();
            _level = level;
            _enemy = new Enemy(level.EnemyName, level.EnemyMaxHp, level.EnemyDamage);

            ApplyUnitTextures();
            UpdateHud();

            Loaded += BattleWindow_Loaded;
            Closed += (_, _) => _timer.Stop();
        }

        private void ApplyUnitTextures()
        {
            PlayerSquare.Fill = UnitTexture.GetPlayerBrush(_character.Id) ?? _character.Brush;
            EnemySquare.Fill = UnitTexture.GetEnemyBrush(_level.Id) ?? Brushes.IndianRed;

            RenderOptions.SetBitmapScalingMode(PlayerSquare, BitmapScalingMode.NearestNeighbor);
            RenderOptions.SetBitmapScalingMode(EnemySquare, BitmapScalingMode.NearestNeighbor);
        }

        private async void BattleWindow_Loaded(object sender, RoutedEventArgs e)
        {
            BuildObstacles();
            BuildHealthPickups();

            double width = Arena.ActualWidth;
            double height = Arena.ActualHeight;

            // Персонаж "выходит" слева.
            _playerX = -PlayerSize;
            _playerY = FindFreeSpawnY(60, height / 2 - PlayerSize / 2, PlayerSize);
            _enemyX = Math.Max(100, width - 130);
            _enemyY = FindFreeSpawnY(_enemyX, height / 2 - EnemySize / 2, EnemySize);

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
            if (_victory || _defeat)
            {
                return;
            }

            UpdateEnemyMovement();
            TryEnemyAttack();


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

            TryMovePlayer(dx, dy);
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (_victory || _defeat)
            {
                return;
            }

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
            if (!_enemy.IsAlive || !_player.IsAlive)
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

            double step = Math.Min(_level.EnemySpeed, distance - EnemyStopDistance);
            TryMoveEnemy(dx / distance * step, dy / distance * step);
        }

        private void TryMovePlayer(double dx, double dy)
        {
            double maxX = Math.Max(0, Arena.ActualWidth - PlayerSize);
            double maxY = Math.Max(0, Arena.ActualHeight - PlayerSize);

            double nextX = Math.Clamp(_playerX + dx, 0, maxX);
            if (!IsBlocked(nextX, _playerY, PlayerSize, PlayerSize))
            {
                _playerX = nextX;
            }

            double nextY = Math.Clamp(_playerY + dy, 0, maxY);
            if (!IsBlocked(_playerX, nextY, PlayerSize, PlayerSize))
            {
                _playerY = nextY;
            }

            ClampPlayer();
            UpdatePositions();
            TryCollectHealthPickup();
        }

        private void TryMoveEnemy(double dx, double dy)
        {
            double maxX = Math.Max(0, Arena.ActualWidth - EnemySize);
            double maxY = Math.Max(0, Arena.ActualHeight - EnemySize);

            double nextX = Math.Clamp(_enemyX + dx, 0, maxX);
            if (!IsBlocked(nextX, _enemyY, EnemySize, EnemySize))
            {
                _enemyX = nextX;
            }

            double nextY = Math.Clamp(_enemyY + dy, 0, maxY);
            if (!IsBlocked(_enemyX, nextY, EnemySize, EnemySize))
            {
                _enemyY = nextY;
            }

            ClampEnemy();
            UpdatePositions();
        }

        private void BuildObstacles()
        {
            _obstacleRects.Clear();
            Brush? texture = ObstacleTexture.GetTiledBrush(_level.Id);
            Brush fallbackFill = ObstacleBrushFor(_level.Id);

            foreach (ObstacleInfo info in _level.Obstacles)
            {
                var rect = new Rect(
                    info.X * Arena.ActualWidth,
                    info.Y * Arena.ActualHeight,
                    info.Width * Arena.ActualWidth,
                    info.Height * Arena.ActualHeight);

                if (rect.Width <= 0 || rect.Height <= 0)
                {
                    continue;
                }

                _obstacleRects.Add(rect);

                var shape = new Rectangle
                {
                    Width = rect.Width,
                    Height = rect.Height,
                    Fill = texture ?? fallbackFill,
                    RadiusX = 3,
                    RadiusY = 3,
                    IsHitTestVisible = false
                };

                RenderOptions.SetBitmapScalingMode(shape, BitmapScalingMode.NearestNeighbor);

                Canvas.SetLeft(shape, rect.X);
                Canvas.SetTop(shape, rect.Y);
                Arena.Children.Insert(0, shape);
            }
        }

        private static Brush ObstacleBrushFor(string levelId)
        {
            return levelId switch
            {
                "stone-cave" => new SolidColorBrush(Color.FromRgb(0x6B, 0x6B, 0x75)),
                "ruined-castle" => new SolidColorBrush(Color.FromRgb(0x7A, 0x76, 0x88)),
                _ => new SolidColorBrush(Color.FromRgb(0x5A, 0x4A, 0x3A))
            };
        }

        private void BuildHealthPickups()
        {
            _healthPickups.Clear();

            foreach (PointInfo point in _level.HealthPickups)
            {
                double x = point.X * Arena.ActualWidth - PickupSize / 2;
                double y = point.Y * Arena.ActualHeight - PickupSize / 2;
                x = Math.Clamp(x, 0, Math.Max(0, Arena.ActualWidth - PickupSize));
                y = Math.Clamp(y, 0, Math.Max(0, Arena.ActualHeight - PickupSize));

                Rect rect = new Rect(x, y, PickupSize, PickupSize);
                if (IsBlocked(x, y, PickupSize, PickupSize))
                {
                    continue;
                }

                var shape = new Rectangle
                {
                    Width = PickupSize,
                    Height = PickupSize,
                    Fill = Brushes.Red,
                    Stroke = Brushes.DarkRed,
                    StrokeThickness = 1,
                    RadiusX = 2,
                    RadiusY = 2,
                    IsHitTestVisible = false
                };

                Canvas.SetLeft(shape, x);
                Canvas.SetTop(shape, y);
                Arena.Children.Add(shape);
                _healthPickups.Add(new HealthPickup(shape, rect));
            }
        }

        private void TryCollectHealthPickup()
        {
            if (_victory || _defeat || !_player.IsAlive)
            {
                return;
            }

            Rect playerRect = new Rect(_playerX, _playerY, PlayerSize, PlayerSize);

            foreach (HealthPickup pickup in _healthPickups)
            {
                if (!pickup.Active)
                {
                    continue;
                }

                if (!playerRect.IntersectsWith(pickup.Rect))
                {
                    continue;
                }

                pickup.Active = false;
                Arena.Children.Remove(pickup.Shape);

                int healAmount = rnd.Next(10, 31);
                int before = _player.CurrentHp;
                _player.Heal(healAmount);
                int healed = _player.CurrentHp - before;

                UpdateHud();
                if (healed > 0)
                {
                    StatusText.Text = $"Хилка: +{healed} HP";
                }

                break;
            }
        }

        private bool IsBlocked(double x, double y, double width, double height)
        {
            var box = new Rect(x, y, width, height);

            foreach (Rect obstacle in _obstacleRects)
            {
                if (box.IntersectsWith(obstacle))
                {
                    return true;
                }
            }

            return false;
        }

        private double FindFreeSpawnY(double x, double startY, double size)
        {
            double maxY = Math.Max(0, Arena.ActualHeight - size);
            double y = Math.Clamp(startY, 0, maxY);

            if (!IsBlocked(x, y, size, size))
            {
                return y;
            }

            for (double offset = 8; offset <= Arena.ActualHeight; offset += 8)
            {
                double up = y - offset;
                if (up >= 0 && !IsBlocked(x, up, size, size))
                {
                    return up;
                }

                double down = y + offset;
                if (down <= maxY && !IsBlocked(x, down, size, size))
                {
                    return down;
                }
            }

            return y;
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
            if (_victory || _defeat || !_enemy.IsAlive || !_player.IsAlive)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            if ((now - _lastPlayerAttackAt).TotalMilliseconds < PlayerAttackCooldownMs)
            {
                return;
            }

            if (DistanceToEnemy() > AttackRange)
            {
                StatusText.Text = "Слишком далеко — подойдите к врагу";
                return;
            }

            _lastPlayerAttackAt = now;
            _player.BaseAttack(_enemy);
            UpdateHud();

            if (!_enemy.IsAlive)
            {
                KillEnemy();
                return;
            }

            StatusText.Text = $"Удар! У врага осталось {_enemy.CurrentHp} HP";
        }

        private void TryEnemyAttack()
        {
            if (_victory || _defeat || !_enemy.IsAlive || !_player.IsAlive)
            {
                return;
            }

            if (DistanceToEnemy() > AttackRange)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            if ((now - _lastEnemyAttackAt).TotalMilliseconds < EnemyAttackCooldownMs)
            {
                return;
            }

            _lastEnemyAttackAt = now;

            int minHit = Math.Max(1, _enemy.BaseDamage / 2);
            int damage = rnd.Next(minHit, _enemy.BaseDamage + 1);
            _player.TakeDamage(damage);
            UpdateHud();

            if (!_player.IsAlive)
            {
                KillPlayer();
                return;
            }

            StatusText.Text = $"{_enemy.Type} ударил вас: -{damage} HP";
        }

        private void KillEnemy()
        {
            _victory = true;
            _pressedKeys.Clear();
            EnemySquare.Fill = Brushes.Gray;
            EnemySquare.Opacity = 0.35;
            StatusText.Text = $"Победа! {_enemy.Type} убит";

            ShowVictoryDialog();
        }

        private void ShowVictoryDialog()
        {
            LevelInfo? nextLevel = LevelInfo.FindNext(_level);
            var dialog = new VictoryWindow(_level, nextLevel)
            {
                Owner = this
            };

            if (dialog.ShowDialog() == true)
            {
                NextLevel = nextLevel;
                Close();
            }
        }

        private void KillPlayer()
        {
            _defeat = true;
            _pressedKeys.Clear();
            PlayerSquare.Fill = Brushes.Gray;
            PlayerSquare.Opacity = 0.35;
            StatusText.Text = $"Вы проиграли! {_enemy.Type} вас убил";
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
                TryMovePlayer(dx, dy);
                return;
            }

            TryMovePlayer(dx / length * step, dy / length * step);
        }

        private void UpdateHud()
        {
            PlayerHpText.Text = $"{_character.Name}: {_player.CurrentHp}/{_player.MaxHp} HP";
            EnemyHpText.Text = $"{_enemy.Type}: {_enemy.CurrentHp}/{_enemy.MaxHp} HP";
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}