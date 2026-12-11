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
                ? $"Вы — хост. Порт {MultiplayerHost.Port}. Ожидание игроков (до {MultiplayerHost.MaxPlayers})."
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
            StartButton.IsEnabled = _session.IsHost && _battleWindow is null;
            StatusText.Text = players.Count == 1 && _session.IsHost
                ? "Подключите других игроков по IP и нажмите «Начать игру»."
                : string.Empty;
        }

        private async void Start_Click(object sender, RoutedEventArgs e)
        {
            if (!_session.IsHost || _battleWindow is not null)
            {
                return;
            }

            StartButton.IsEnabled = false;

            await _session.SendAsync(new NetMessage
            {
                Type = "start",
                LevelId = _level.Id,
                EnemyName = _level.EnemyName,
                EnemyMaxHp = _level.EnemyMaxHp,
                EnemyDamage = _level.EnemyDamage,
                EnemySpeed = _level.EnemySpeed
            });

            OpenBattleWindow();
        }

        private void OnMessageReceived(NetMessage message)
        {
            switch (message.Type)
            {
                case "start":
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (!_leaving)
                        {
                            LevelInfo? synced = LevelInfo.FindById(message.LevelId);
                            if (synced is not null)
                            {
                                _level = synced;
                                LevelText.Text = $"Уровень: {_level.Name}";
                            }

                            OpenBattleWindow();
                        }
                    }));
                    break;

                case "return":
                    Dispatcher.BeginInvoke(new Action(() => _battleWindow?.Close()));
                    break;
            }
        }

        private void OpenBattleWindow()
        {
            if (_battleWindow is not null || _leaving)
            {
                return;
            }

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

                StartButton.IsEnabled = _session.IsHost;

                if (_session.IsHost)
                {
                    _ = _session.SendAsync(new NetMessage { Type = "return" });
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