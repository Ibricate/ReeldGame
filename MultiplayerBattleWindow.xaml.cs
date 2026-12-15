using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using ReeldGame.Models;
using ReeldGame.Networking;

namespace ReeldGame
{
    public partial class MultiplayerBattleWindow : Window
    {
        private const double PlayerSize = 32;
        private const double EnemySize = 32;
        private const double PickupSize = 12;
        private const double MoveSpeed = 4.5;
        private const double AttackRange = 54;
        private const double EnemyStopDistance = 40;
        private const int EnemyAttackCooldownMs = 800;
        private const int PlayerAttackCooldownMs = 500;

        private sealed class BattlePlayer
        {
            public int Id { get; init; }
            public string Name { get; set; } = string.Empty;
            public string CharacterId { get; set; } = CharacterInfo.Knight.Id;
            public CharacterInfo Character => CharacterInfo.FindById(CharacterId);
            public double X { get; set; }
            public double Y { get; set; }
            public int Hp { get; set; }
            public int MaxHp { get; set; }
            public bool Alive { get; set; } = true;
            public bool IsHost { get; init; }
            public DateTime LastAttackAt { get; set; } = DateTime.MinValue;
        }

        private sealed class PlayerVisual
        {
            public PlayerVisual(Rectangle rectangle, TextBlock label)
            {
                Rectangle = rectangle;
                Label = label;
            }

            public Rectangle Rectangle { get; }
            public TextBlock Label { get; }
        }

        private sealed class HealthPickup
        {
            public HealthPickup(int id, Rectangle shape, Rect rect)
            {
                Id = id;
                Shape = shape;
                Rect = rect;
            }

            public int Id { get; }
            public Rectangle Shape { get; }
            public Rect Rect { get; }
            public bool Active { get; set; } = true;
        }

        private readonly IMultiplayerSession _session;
        private readonly LevelInfo _level;
        private readonly bool _isHost;
        private readonly int _localId;
        private readonly Dictionary<int, BattlePlayer> _players = new();
        private readonly Dictionary<int, PlayerVisual> _visuals = new();
        private readonly Dictionary<int, HealthPickup> _healthPickups = new();
        private readonly HashSet<Key> _pressedKeys = new();
        private readonly List<Rect> _obstacleRects = new();
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };

        private Rectangle? _enemyRectangle;
        private TextBlock? _enemyLabel;
        private double _enemyX;
        private double _enemyY;
        private string _enemyName;
        private int _enemyHp;
        private int _enemyMaxHp;
        private int _enemyDamage;
        private double _enemySpeed;
        private bool _victory;
        private bool _defeat;
        private bool _closing;
        private bool _victoryDialogShown;
        private bool _pendingStartFromHost;
        private bool _closeRequested;
        private VictoryWindow? _victoryDialog;
        private int _tick;
        private DateTime _lastMoveSent = DateTime.MinValue;
        private DateTime _lastEnemyAttackAt = DateTime.MinValue;
        private DateTime _lastLocalAttackAt = DateTime.MinValue;

        public LevelInfo? NextLevel { get; private set; }

        public MultiplayerBattleWindow(IMultiplayerSession session, LevelInfo level)
        {
            InitializeComponent();

            _session = session;
            _level = level;
            _isHost = session.IsHost;
            _localId = session.LocalPlayerId;
            _enemyName = level.EnemyName;
            _enemyMaxHp = level.EnemyMaxHp;
            _enemyHp = _enemyMaxHp;
            _enemyDamage = level.EnemyDamage;
            _enemySpeed = level.EnemySpeed;

            if (_isHost)
            {
                foreach (NetPlayerState player in session.GetPlayers())
                {
                    CharacterInfo character = CharacterInfo.FindById(player.CharacterId);
                    _players[player.Id] = new BattlePlayer
                    {
                        Id = player.Id,
                        Name = player.Name,
                        CharacterId = character.Id,
                        Hp = character.MaxHp,
                        MaxHp = character.MaxHp,
                        Alive = true,
                        IsHost = player.IsHost
                    };
                }
            }

            _session.MessageReceived += OnSessionMessage;
            _session.Disconnected += OnSessionDisconnected;

            Loaded += OnLoaded;
            Closed += OnClosed;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            BuildObstacles();

            double width = Arena.ActualWidth;
            double height = Arena.ActualHeight;

            if (_isHost)
            {
                _enemyX = Math.Max(120, width - 140);
                _enemyY = FindFreeSpawnY(_enemyX, height / 2 - EnemySize / 2, EnemySize);

                AssignSpawnPositions(width, height);
                BuildHealthPickups();
                EnsureEnemyVisual();
                SyncAllVisuals();
                UpdateHud();
                BroadcastState($"Бой начался! Игроков: {_players.Count}.");
            }
            else
            {
                StatusText.Text = "Ожидание данных от хоста...";
            }

            _timer.Tick += GameLoop;
            _timer.Start();
            Arena.Focus();
            Keyboard.Focus(Arena);
        }

        private void AssignSpawnPositions(double width, double height)
        {
            List<BattlePlayer> players = _players.Values.OrderBy(p => p.Id).ToList();
            double centerY = height / 2;

            for (int i = 0; i < players.Count; i++)
            {
                BattlePlayer player = players[i];
                player.X = 36 + (i / 2) * 46;
                player.Y = centerY + (i - (players.Count - 1) / 2.0) * 56 - PlayerSize / 2;
                ClampPlayer(player);
                player.Y = FindFreeSpawnY(player.X, player.Y, PlayerSize);
            }
        }

        private void GameLoop(object? sender, EventArgs e)
        {
            _tick++;

            if (_closing || _victory || _defeat)
            {
                return;
            }

            if (_isHost)
            {
                UpdateEnemyMovement();
                TryEnemyAttackHost();
            }

            if (_isHost && _tick % 3 == 0)
            {
                SyncPlayersFromSession();
                BroadcastState(null);
            }

            if (!_players.TryGetValue(_localId, out BattlePlayer? me) || !me.Alive)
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

            TryMovePlayer(me, dx, dy);

            if (_isHost)
            {
                TryCollectHealthPickupsHost(me);
            }
            else if ((DateTime.UtcNow - _lastMoveSent).TotalMilliseconds >= 40)
            {
                _lastMoveSent = DateTime.UtcNow;
                _ = _session.SendAsync(new NetMessage
                {
                    Type = "move",
                    X = me.X,
                    Y = me.Y
                });
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (_closing || _victory || _defeat)
            {
                return;
            }

            if (e.Key == Key.Space)
            {
                TryAttackLocal();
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

        private void TryAttackLocal()
        {
            if (!_players.TryGetValue(_localId, out BattlePlayer? me) || !me.Alive)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            if ((now - _lastLocalAttackAt).TotalMilliseconds < PlayerAttackCooldownMs)
            {
                return;
            }

            if (_isHost)
            {
                _lastLocalAttackAt = now;
                ProcessAttack(_localId);
                return;
            }

            if (DistanceToEnemy(me.X, me.Y) > AttackRange)
            {
                StatusText.Text = "Слишком далеко — подойдите к врагу";
                return;
            }

            _lastLocalAttackAt = now;
            StatusText.Text = "Удар...";
            _ = _session.SendAsync(new NetMessage
            {
                Type = "attack",
                X = me.X,
                Y = me.Y
            });
        }

        private void OnSessionMessage(NetMessage message)
        {
            Dispatcher.BeginInvoke(new Action(() => HandleMessage(message)));
        }

        private void HandleMessage(NetMessage message)
        {
            if (_closing)
            {
                return;
            }

            if (_isHost)
            {
                switch (message.Type)
                {
                    case "move":
                        ApplyRemotePosition(message);
                        break;

                    case "attack":
                        ApplyRemotePosition(message);
                        ProcessAttack(message.PlayerId);
                        break;
                }

                return;
            }

            if (message.Type == "start")
            {
                _pendingStartFromHost = true;
                RequestCloseFromPopup();
                return;
            }

            switch (message.Type)
            {
                case "state":
                    ApplyState(message);
                    break;

                case "return":
                    _closeRequested = true;
                    RequestCloseFromPopup();
                    break;
            }
        }

        private void ApplyRemotePosition(NetMessage message)
        {
            if (_victory || _defeat)
            {
                return;
            }

            if (!_players.TryGetValue(message.PlayerId, out BattlePlayer? player) || !player.Alive)
            {
                return;
            }

            player.X = ClampX(message.X);
            player.Y = ClampY(message.Y);
            UpdatePlayerVisual(player);

            if (_isHost)
            {
                TryCollectHealthPickupsHost(player);
            }
        }

        private void ProcessAttack(int playerId)
        {
            if (_victory || _defeat)
            {
                return;
            }

            if (!_players.TryGetValue(playerId, out BattlePlayer? player) || !player.Alive)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            if ((now - player.LastAttackAt).TotalMilliseconds < PlayerAttackCooldownMs)
            {
                return;
            }

            if (DistanceToEnemy(player.X, player.Y) > AttackRange)
            {
                if (playerId == _localId)
                {
                    StatusText.Text = "Слишком далеко — подойдите к врагу";
                }

                return;
            }

            player.LastAttackAt = now;
            _enemyHp = Math.Max(0, _enemyHp - player.Character.Damage);
            string status;

            if (_enemyHp == 0)
            {
                _victory = true;
                status = $"Победа! {_enemyName} убит.";
            }
            else
            {
                status = $"Удар! У врага {_enemyHp} HP.";
            }

            StatusText.Text = status;
            UpdatePlayerVisual(player);
            EnsureEnemyVisual();
            UpdateHud();
            BroadcastState(status);

            if (_victory)
            {
                QueueVictoryDialog();
            }
        }

        private void TryEnemyAttackHost()
        {
            if (!_isHost || _victory || _defeat || _enemyHp <= 0)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            if ((now - _lastEnemyAttackAt).TotalMilliseconds < EnemyAttackCooldownMs)
            {
                return;
            }

            BattlePlayer? target = null;
            double bestDistance = double.MaxValue;

            foreach (BattlePlayer player in _players.Values)
            {
                if (!player.Alive)
                {
                    continue;
                }

                double distance = DistanceToEnemy(player.X, player.Y);
                if (distance <= AttackRange && distance < bestDistance)
                {
                    bestDistance = distance;
                    target = player;
                }
            }

            if (target is null)
            {
                return;
            }

            _lastEnemyAttackAt = now;

            int minHit = Math.Max(1, _enemyDamage / 2);
            int damage = Random.Shared.Next(minHit, _enemyDamage + 1);
            target.Hp = Math.Max(0, target.Hp - damage);

            if (target.Hp == 0)
            {
                target.Alive = false;
            }

            string status = $"{_enemyName} ударил {target.Name}: -{damage} HP.";

            if (_players.Values.All(p => !p.Alive))
            {
                _defeat = true;
                status = "Все игроки погибли. Поражение.";
            }

            StatusText.Text = status;
            UpdatePlayerVisual(target);
            EnsureEnemyVisual();
            UpdateHud();
            BroadcastState(status);
        }

        private void ApplyState(NetMessage message)
        {
            _enemyX = message.EnemyX;
            _enemyY = message.EnemyY;
            _enemyHp = message.EnemyHp;

            if (message.EnemyMaxHp > 0)
            {
                _enemyMaxHp = message.EnemyMaxHp;
            }

            if (message.EnemyDamage > 0)
            {
                _enemyDamage = message.EnemyDamage;
            }

            if (message.EnemySpeed > 0)
            {
                _enemySpeed = message.EnemySpeed;
            }

            if (!string.IsNullOrWhiteSpace(message.EnemyName))
            {
                _enemyName = message.EnemyName;
            }

            _victory = message.Victory;
            _defeat = message.Defeat;

            List<NetPlayerState> incoming = message.Players ?? new List<NetPlayerState>();
            HashSet<int> ids = incoming.Select(p => p.Id).ToHashSet();

            foreach (int removedId in _players.Keys.Where(id => !ids.Contains(id)).ToList())
            {
                _players.Remove(removedId);
                RemoveVisual(removedId);
            }

            foreach (NetPlayerState state in incoming)
            {
                if (!_players.TryGetValue(state.Id, out BattlePlayer? player))
                {
                    CharacterInfo character = CharacterInfo.FindById(state.CharacterId);
                    player = new BattlePlayer
                    {
                        Id = state.Id,
                        Name = state.Name,
                        CharacterId = character.Id,
                        X = state.X,
                        Y = state.Y,
                        Hp = state.Hp > 0 ? state.Hp : character.MaxHp,
                        MaxHp = state.MaxHp > 0 ? state.MaxHp : character.MaxHp,
                        Alive = state.Alive,
                        IsHost = state.IsHost
                    };

                    _players[state.Id] = player;
                }
                else
                {
                    if (state.Id != _localId)
                    {
                        player.X = state.X;
                        player.Y = state.Y;
                    }

                    CharacterInfo character = CharacterInfo.FindById(state.CharacterId);
                    player.Name = state.Name;
                    player.CharacterId = character.Id;
                    player.Hp = state.Hp;
                    player.MaxHp = state.MaxHp > 0 ? state.MaxHp : character.MaxHp;
                    player.Alive = state.Alive;
                }
            }

            SyncHealthPickupsFromState(message.Pickups);
            EnsureEnemyVisual();
            SyncAllVisuals();
            UpdateHud();

            if (!string.IsNullOrWhiteSpace(message.Text))
            {
                StatusText.Text = message.Text;
            }

            if (_victory)
            {
                StatusText.Text = $"Победа! {_enemyName} убит.";
                QueueVictoryDialog();
            }
            else if (_defeat)
            {
                StatusText.Text = "Все игроки погибли. Поражение.";
            }
        }

        private void QueueVictoryDialog()
        {
            if (_victoryDialogShown)
            {
                return;
            }

            _victoryDialogShown = true;
            Dispatcher.BeginInvoke(new Action(ShowVictoryDialog));
        }

        private void ShowVictoryDialog()
        {
            if (_closing)
            {
                return;
            }

            LevelInfo? nextLevel = LevelInfo.FindNext(_level);
            _victoryDialog = new VictoryWindow(_level, nextLevel)
            {
                Owner = this
            };

            bool? result = _victoryDialog.ShowDialog();
            _victoryDialog = null;

            if (_closing)
            {
                return;
            }

            if (_closeRequested)
            {
                Close();
                return;
            }

            if (result == true || _pendingStartFromHost)
            {
                if (_isHost && result == true)
                {
                    NextLevel = nextLevel;
                }

                Close();
            }
        }

        private void RequestCloseFromPopup()
        {
            if (_victoryDialog is not null)
            {
                _victoryDialog.Close();
            }
            else
            {
                Close();
            }
        }

        private void SyncPlayersFromSession()
        {
            IReadOnlyList<NetPlayerState> sessionPlayers = _session.GetPlayers();
            HashSet<int> ids = sessionPlayers.Select(p => p.Id).ToHashSet();

            foreach (int removedId in _players.Keys
                         .Where(id => id != _localId && !ids.Contains(id))
                         .ToList())
            {
                _players.Remove(removedId);
                RemoveVisual(removedId);
            }

            double height = Arena.ActualHeight;

            foreach (NetPlayerState state in sessionPlayers)
            {
                if (_players.ContainsKey(state.Id))
                {
                    continue;
                }

                CharacterInfo character = CharacterInfo.FindById(state.CharacterId);
                _players[state.Id] = new BattlePlayer
                {
                    Id = state.Id,
                    Name = state.Name,
                    CharacterId = character.Id,
                    X = 36,
                    Y = FindFreeSpawnY(36, height / 2 - PlayerSize / 2, PlayerSize),
                    Hp = character.MaxHp,
                    MaxHp = character.MaxHp,
                    Alive = true,
                    IsHost = state.IsHost
                };
            }
        }

        private void SyncAllVisuals()
        {
            foreach (BattlePlayer player in _players.Values.OrderBy(p => p.Id))
            {
                UpdatePlayerVisual(player);
            }
        }

        private void UpdatePlayerVisual(BattlePlayer player)
        {
            if (!_visuals.TryGetValue(player.Id, out PlayerVisual? visual))
            {
                var rectangle = new Rectangle
                {
                    Width = PlayerSize,
                    Height = PlayerSize,
                    RadiusX = 2,
                    RadiusY = 2,
                    StrokeThickness = 1
                };

                RenderOptions.SetBitmapScalingMode(rectangle, BitmapScalingMode.NearestNeighbor);

                var label = new TextBlock
                {
                    Foreground = Brushes.White,
                    FontSize = 11
                };

                Arena.Children.Add(rectangle);
                Arena.Children.Add(label);

                visual = new PlayerVisual(rectangle, label);
                _visuals[player.Id] = visual;
            }

            Canvas.SetLeft(visual.Rectangle, player.X);
            Canvas.SetTop(visual.Rectangle, player.Y);
            Canvas.SetLeft(visual.Label, Math.Max(0, player.X - 6));
            Canvas.SetTop(visual.Label, Math.Max(0, player.Y - 17));

            Brush playerColor = player.Character.Brush;
            Brush playerTexture = UnitTexture.GetPlayerBrush(player.CharacterId) ?? playerColor;

            visual.Rectangle.Fill = player.Alive ? playerTexture : Brushes.Gray;
            visual.Rectangle.Opacity = player.Alive ? 1 : 0.35;
            visual.Rectangle.Stroke = player.Alive
                ? (player.Id == _localId ? Brushes.White : playerColor)
                : Brushes.Transparent;
            visual.Rectangle.StrokeThickness = player.Alive
                ? (player.Id == _localId ? 2 : 1)
                : 0;

            visual.Label.Text = $"{player.Name} {player.Hp}";
            visual.Label.Foreground = player.Alive ? Brushes.White : Brushes.LightGray;
        }

        private void RemoveVisual(int playerId)
        {
            if (!_visuals.Remove(playerId, out PlayerVisual? visual))
            {
                return;
            }

            Arena.Children.Remove(visual.Rectangle);
            Arena.Children.Remove(visual.Label);
        }

        private void EnsureEnemyVisual()
        {
            if (_enemyRectangle is null || _enemyLabel is null)
            {
                _enemyRectangle = new Rectangle
                {
                    Width = EnemySize,
                    Height = EnemySize,
                    RadiusX = 2,
                    RadiusY = 2
                };

                RenderOptions.SetBitmapScalingMode(_enemyRectangle, BitmapScalingMode.NearestNeighbor);

                _enemyLabel = new TextBlock
                {
                    Foreground = Brushes.White,
                    FontSize = 12
                };

                Arena.Children.Add(_enemyRectangle);
                Arena.Children.Add(_enemyLabel);
            }

            Canvas.SetLeft(_enemyRectangle, _enemyX);
            Canvas.SetTop(_enemyRectangle, _enemyY);
            Canvas.SetLeft(_enemyLabel, Math.Max(0, _enemyX - 8));
            Canvas.SetTop(_enemyLabel, Math.Max(0, _enemyY - 18));

            _enemyRectangle.Fill = _victory
                ? Brushes.Gray
                : (UnitTexture.GetEnemyBrush(_level.Id) ?? Brushes.IndianRed);
            _enemyRectangle.Opacity = _victory ? 0.35 : 1;
            _enemyLabel.Text = $"{_enemyName} {_enemyHp}";
        }

        private void UpdateHud()
        {
            if (_players.TryGetValue(_localId, out BattlePlayer? me))
            {
                PlayerHpText.Text = $"{me.Character.Name}: {me.Hp}/{me.MaxHp} HP";
            }
            else
            {
                PlayerHpText.Text = "Игрок: ...";
            }

            EnemyHpText.Text = $"{_enemyName}: {_enemyHp}/{_enemyMaxHp} HP";
        }

        private void BroadcastState(string? status)
        {
            var message = new NetMessage
            {
                Type = "state",
                Text = status,
                Players = _players.Values.OrderBy(p => p.Id).Select(p => new NetPlayerState
                {
                    Id = p.Id,
                    Name = p.Name,
                    CharacterId = p.CharacterId,
                    X = p.X,
                    Y = p.Y,
                    Hp = p.Hp,
                    MaxHp = p.MaxHp,
                    Alive = p.Alive,
                    IsHost = p.IsHost
                }).ToList(),
                EnemyX = _enemyX,
                EnemyY = _enemyY,
                EnemyHp = _enemyHp,
                EnemyMaxHp = _enemyMaxHp,
                EnemyName = _enemyName,
                EnemyDamage = _enemyDamage,
                EnemySpeed = _enemySpeed,
                LevelId = _level.Id,
                Pickups = _healthPickups.Values.OrderBy(p => p.Id).Select(p => new NetPickupState
                {
                    Id = p.Id,
                    X = p.Rect.X,
                    Y = p.Rect.Y,
                    Active = p.Active
                }).ToList(),
                Victory = _victory,
                Defeat = _defeat
            };

            _ = _session.SendAsync(message);
        }

        private double DistanceToEnemy(double x, double y)
        {
            double dx = x + PlayerSize / 2 - (_enemyX + EnemySize / 2);
            double dy = y + PlayerSize / 2 - (_enemyY + EnemySize / 2);
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // Враг не стоит на месте: хост ведёт его к ближайшему живому игроку,
        // а клиенты получают актуальные координаты в сообщении "state".
        private void UpdateEnemyMovement()
        {
            if (_enemyHp <= 0)
            {
                return;
            }

            BattlePlayer? target = null;
            double bestDistance = double.MaxValue;

            foreach (BattlePlayer player in _players.Values)
            {
                if (!player.Alive)
                {
                    continue;
                }

                double distance = DistanceToEnemy(player.X, player.Y);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    target = player;
                }
            }

            if (target is null || bestDistance <= EnemyStopDistance)
            {
                return;
            }

            double dx = (target.X + PlayerSize / 2) - (_enemyX + EnemySize / 2);
            double dy = (target.Y + PlayerSize / 2) - (_enemyY + EnemySize / 2);
            double distanceToTarget = Math.Sqrt(dx * dx + dy * dy);

            if (distanceToTarget == 0)
            {
                return;
            }

            double step = Math.Min(_enemySpeed, distanceToTarget - EnemyStopDistance);
            if (step <= 0)
            {
                return;
            }

            TryMoveEnemy(dx / distanceToTarget * step, dy / distanceToTarget * step);
        }

        private void TryMovePlayer(BattlePlayer player, double dx, double dy)
        {
            double maxX = Math.Max(0, Arena.ActualWidth - PlayerSize);
            double maxY = Math.Max(0, Arena.ActualHeight - PlayerSize);

            double nextX = Math.Clamp(player.X + dx, 0, maxX);
            if (!IsBlocked(nextX, player.Y, PlayerSize, PlayerSize))
            {
                player.X = nextX;
            }

            double nextY = Math.Clamp(player.Y + dy, 0, maxY);
            if (!IsBlocked(player.X, nextY, PlayerSize, PlayerSize))
            {
                player.Y = nextY;
            }

            ClampPlayer(player);
            UpdatePlayerVisual(player);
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
            EnsureEnemyVisual();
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
            int id = 0;

            foreach (PointInfo point in _level.HealthPickups)
            {
                double x = point.X * Arena.ActualWidth - PickupSize / 2;
                double y = point.Y * Arena.ActualHeight - PickupSize / 2;
                x = Math.Clamp(x, 0, Math.Max(0, Arena.ActualWidth - PickupSize));
                y = Math.Clamp(y, 0, Math.Max(0, Arena.ActualHeight - PickupSize));

                if (IsBlocked(x, y, PickupSize, PickupSize))
                {
                    continue;
                }

                Rect rect = new Rect(x, y, PickupSize, PickupSize);
                var shape = CreateHealthPickupShape();
                Canvas.SetLeft(shape, x);
                Canvas.SetTop(shape, y);
                Arena.Children.Add(shape);

                _healthPickups[id] = new HealthPickup(id, shape, rect);
                id++;
            }
        }

        private static Rectangle CreateHealthPickupShape()
        {
            return new Rectangle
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
        }

        private void TryCollectHealthPickupsHost(BattlePlayer player)
        {
            if (!_isHost || _victory || _defeat || !player.Alive)
            {
                return;
            }

            Rect playerRect = new Rect(player.X, player.Y, PlayerSize, PlayerSize);

            foreach (HealthPickup pickup in _healthPickups.Values)
            {
                if (!pickup.Active || !playerRect.IntersectsWith(pickup.Rect))
                {
                    continue;
                }

                pickup.Active = false;
                Arena.Children.Remove(pickup.Shape);

                int healAmount = Random.Shared.Next(10, 31);
                int before = player.Hp;
                player.Hp = Math.Min(player.MaxHp, player.Hp + healAmount);
                int healed = player.Hp - before;

                UpdatePlayerVisual(player);
                UpdateHud();

                string text = healed > 0
                    ? $"{player.Name} подобрал хилку: +{healed} HP"
                    : $"{player.Name} подобрал хилку";
                StatusText.Text = text;
                BroadcastState(text);
                break;
            }
        }

        private void SyncHealthPickupsFromState(List<NetPickupState>? pickups)
        {
            if (pickups is null)
            {
                return;
            }

            foreach (NetPickupState state in pickups)
            {
                if (_healthPickups.TryGetValue(state.Id, out HealthPickup? existing))
                {
                    if (existing.Active && !state.Active)
                    {
                        existing.Active = false;
                        Arena.Children.Remove(existing.Shape);
                    }

                    continue;
                }

                var rect = new Rect(state.X, state.Y, PickupSize, PickupSize);
                var shape = CreateHealthPickupShape();
                Canvas.SetLeft(shape, state.X);
                Canvas.SetTop(shape, state.Y);
                Arena.Children.Add(shape);

                var pickup = new HealthPickup(state.Id, shape, rect) { Active = state.Active };
                _healthPickups[state.Id] = pickup;

                if (!state.Active)
                {
                    Arena.Children.Remove(shape);
                }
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

        private void ClampPlayer(BattlePlayer player)
        {
            player.X = ClampX(player.X);
            player.Y = ClampY(player.Y);
        }

        private double ClampX(double x)
        {
            return Math.Clamp(x, 0, Math.Max(0, Arena.ActualWidth - PlayerSize));
        }

        private double ClampY(double y)
        {
            return Math.Clamp(y, 0, Math.Max(0, Arena.ActualHeight - PlayerSize));
        }

        private void OnSessionDisconnected(string reason)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!_closing)
                {
                    StatusText.Text = reason;
                }
            }));
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            _closing = true;
            _timer.Stop();
            _timer.Tick -= GameLoop;
            _session.MessageReceived -= OnSessionMessage;
            _session.Disconnected -= OnSessionDisconnected;
        }
    }
}