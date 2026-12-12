using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ReeldGame.Models;
using ReeldGame.Networking;

namespace ReeldGame
{
    public partial class MultiplayerLobby : UserControl
    {
        private readonly IMultiplayerSession _session;
        private LevelInfo _level;
        private MultiplayerBattleWindow? _battleWindow;
        private bool _leaving;
        private bool _pendingStart;

        public MultiplayerLobby(IMultiplayerSession session, LevelInfo level)
        {
            InitializeComponent();

            _session = session;
            _level = level;

            _session.LobbyUpdated += OnLobbyUpdated;
            _session.MessageReceived += OnMessageReceived;
            _session.Disconnected += OnDisconnected;
            Unloaded += OnUnloaded;

            RoleText.Text = session.IsHost
                ? $"Вы — хост. IP {string.Join(", ", MultiplayerHost._localAddresses?.Select(a => a.ToString()) ?? Enumerable.Empty<string>())} Порт {MultiplayerHost.Port}. Ожидание игроков (до {MultiplayerHost.MaxPlayers})."
                : "Вы подключены к хосту. Ожидание начала игры.";
            LevelText.Text = $"Уровень: {_level.Name}";

            StartButton.Visibility = session.IsHost ? Visibility.Visible : Visibility.Collapsed;
            UpdatePlayers();
        }

        private void OnLobbyUpdated()
        {
            Dispatcher.BeginInvoke(new Action(UpdatePlayers));
        }

        private void UpdatePlayers()
        {
            if (_leaving)
            {
                return;
            }

            IReadOnlyList<NetPlayerState> players = _session.GetPlayers();
            PlayersPanel.Children.Clear();

            foreach (NetPlayerState player in players.OrderBy(p => p.Id))
            {
                CharacterInfo character = CharacterInfo.FindById(player.CharacterId);
                string hostMark = player.IsHost ? " — хост" : string.Empty;
                string selfMark = player.Id == _session.LocalPlayerId ? " (вы)" : string.Empty;

                PlayersPanel.Children.Add(new TextBlock
                {
                    Text = $"{player.Id + 1}. {player.Name} — {character.Name}{hostMark}{selfMark}",
                    Foreground = Brushes.White,
                    FontSize = 16,
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }

            CountText.Text = $"Игроки: {players.Count} / {MultiplayerHost.MaxPlayers}";
            StartButton.IsEnabled = _session.IsHost && _battleWindow is null && !_pendingStart;
            StatusText.Text = players.Count == 1 && _session.IsHost
                ? "Подключите других игроков по IP и нажмите «Начать игру»."
                : string.Empty;
        }

        private async void Start_Click(object sender, RoutedEventArgs e)
        {
            if (!_session.IsHost || _battleWindow is not null || _pendingStart)
            {
                return;
            }

            _pendingStart = true;
            StartButton.IsEnabled = false;

            await _session.SendAsync(CreateStartMessage());
            OpenBattleWindow();
        }

        private NetMessage CreateStartMessage()
        {
            return new NetMessage
            {
                Type = "start",
                LevelId = _level.Id,
                EnemyName = _level.EnemyName,
                EnemyMaxHp = _level.EnemyMaxHp,
                EnemyDamage = _level.EnemyDamage,
                EnemySpeed = _level.EnemySpeed
            };
        }

        private async Task AdvanceToNextLevelAsync(LevelInfo nextLevel)
        {
            _pendingStart = true;
            _level = nextLevel;
            GameSession.SelectedLevel = nextLevel;
            LevelText.Text = $"Уровень: {_level.Name}";
            StartButton.IsEnabled = false;

            await _session.SendAsync(CreateStartMessage());

            if (_leaving)
            {
                return;
            }

            _ = Dispatcher.BeginInvoke(new Action(OpenBattleWindow));
        }

        private void OnMessageReceived(NetMessage message)
        {
            switch (message.Type)
            {
                case "start":
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_leaving)
                        {
                            return;
                        }

                        LevelInfo? synced = LevelInfo.FindById(message.LevelId);
                        if (synced is not null)
                        {
                            _level = synced;
                            GameSession.SelectedLevel = synced;
                            LevelText.Text = $"Уровень: {_level.Name}";
                        }

                        if (_battleWindow is not null)
                        {
                            _pendingStart = true;
                            return;
                        }

                        OpenBattleWindow();
                    }));
                    break;

                case "return":
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _pendingStart = false;
                    }));
                    break;
            }
        }

        private void OpenBattleWindow()
        {
            if (_battleWindow is not null || _leaving)
            {
                return;
            }

            _pendingStart = false;
            StartButton.IsEnabled = false;

            var battleWindow = new MultiplayerBattleWindow(_session, _level);
            _battleWindow = battleWindow;

            if (Window.GetWindow(this) is Window owner)
            {
                battleWindow.Owner = owner;
            }

            battleWindow.Closed += (_, _) =>
            {
                _battleWindow = null;

                if (_leaving)
                {
                    return;
                }

                LevelInfo? nextLevel = battleWindow.NextLevel;

                if (_session.IsHost)
                {
                    if (nextLevel is not null)
                    {
                        _ = AdvanceToNextLevelAsync(nextLevel);
                        return;
                    }

                    StartButton.IsEnabled = true;
                    _ = _session.SendAsync(new NetMessage { Type = "return" });
                    return;
                }

                if (_pendingStart)
                {
                    _pendingStart = false;
                    Dispatcher.BeginInvoke(new Action(OpenBattleWindow));
                }
            };

            battleWindow.ShowDialog();
        }

        private void OnDisconnected(string reason)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_leaving)
                {
                    return;
                }

                _leaving = true;
                _battleWindow?.Close();
                _session.Dispose();

                MessageBox.Show(reason, "Сетевая игра", MessageBoxButton.OK, MessageBoxImage.Information);

                if (Window.GetWindow(this) is MainWindow mainWindow)
                {
                    mainWindow.ChangeWindow(new MultiplayerMenu());
                }
            }));
        }

        private void Leave_Click(object sender, RoutedEventArgs e)
        {
            _leaving = true;
            _battleWindow?.Close();
            _session.Dispose();

            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.ChangeWindow(new SelectTypeGame());
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_leaving)
            {
                return;
            }

            _leaving = true;
            _battleWindow?.Close();
            _session.Dispose();
        }
    }
}