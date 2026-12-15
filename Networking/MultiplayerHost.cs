using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ReeldGame.Models;

namespace ReeldGame.Networking
{
    public sealed class MultiplayerHost : IMultiplayerSession
    {
        public const int Port = 14242;
        public const int MaxPlayers = 4;
        public static IPAddress[] _localAddresses = Dns.GetHostAddresses(Dns.GetHostName())
            .Where(address => address.AddressFamily == AddressFamily.InterNetwork)
            .ToArray();
        private sealed class ClientConnection
        {
            public TcpClient Tcp { get; init; } = null!;
            public StreamReader Reader { get; init; } = null!;
            public StreamWriter Writer { get; init; } = null!;
            public int PlayerId { get; set; }
            public SemaphoreSlim WriteLock { get; } = new(1, 1);

            public async Task SendAsync(NetMessage message)
            {
                await WriteLock.WaitAsync();
                try
                {
                    await Writer.WriteLineAsync(NetJson.Serialize(message));
                    await Writer.FlushAsync();
                }
                finally
                {
                    WriteLock.Release();
                }
            }
        }

        private readonly object _sync = new();
        private readonly List<ClientConnection> _clients = new();
        private readonly List<NetPlayerState> _players = new();
        private readonly TcpListener _listener = new(IPAddress.Any, Port);
        private readonly CancellationTokenSource _cts = new();
        private bool _started;

        public MultiplayerHost(string name, CharacterInfo character)
        {
            LocalName = name;
            _players.Add(new NetPlayerState
            {
                Id = 0,
                Name = name,
                CharacterId = character.Id,
                IsHost = true,
                MaxHp = character.MaxHp,
                Hp = character.MaxHp,
                Alive = true
            });
        }

        public int LocalPlayerId => 0;
        public string LocalName { get; }
        public bool IsHost => true;

        public event Action? LobbyUpdated;
        public event Action<NetMessage>? MessageReceived;
        public event Action<string>? Disconnected;

        public void Start()
        {
            if (_started)
            {
                return;
            }

            _started = true;
            _listener.Start();
            _ = AcceptLoopAsync();
        }

        public IReadOnlyList<NetPlayerState> GetPlayers()
        {
            lock (_sync)
            {
                return _players.Select(p => p.Clone()).ToList();
            }
        }

        private async Task AcceptLoopAsync()
        {
            while (!_cts.IsCancellationRequested)
            {
                TcpClient tcp;
                try
                {
                    tcp = await _listener.AcceptTcpClientAsync(_cts.Token);
                }
                catch
                {
                    break;
                }

                _ = HandleClientAsync(tcp);
            }
        }

        private async Task HandleClientAsync(TcpClient tcp)
        {
            ClientConnection? connection = null;

            try
            {
                NetworkStream stream = tcp.GetStream();
                var reader = new StreamReader(stream, new UTF8Encoding(false));
                var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };

                connection = new ClientConnection
                {
                    Tcp = tcp,
                    Reader = reader,
                    Writer = writer
                };

                string? firstLine = await reader.ReadLineAsync(_cts.Token);
                NetMessage? hello = NetJson.Deserialize(firstLine);
                if (hello is null || hello.Type != "hello")
                {
                    tcp.Close();
                    return;
                }

                bool full;
                int playerId = 0;

                lock (_sync)
                {
                    full = _clients.Count >= MaxPlayers - 1;
                    if (!full)
                    {
                        CharacterInfo character = CharacterInfo.FindById(hello.CharacterId);
                        playerId = _players.Count == 0 ? 1 : _players.Max(p => p.Id) + 1;
                        connection.PlayerId = playerId;
                        _clients.Add(connection);
                        _players.Add(new NetPlayerState
                        {
                            Id = playerId,
                            Name = string.IsNullOrWhiteSpace(hello.Name) ? $"Игрок {playerId + 1}" : hello.Name.Trim(),
                            CharacterId = character.Id,
                            IsHost = false,
                            MaxHp = character.MaxHp,
                            Hp = character.MaxHp,
                            Alive = true
                        });
                    }
                }

                if (full)
                {
                    await connection.SendAsync(new NetMessage
                    {
                        Type = "error",
                        Text = "Лобби заполнено: максимум 4 игрока."
                    });
                    tcp.Close();
                    return;
                }

                await connection.SendAsync(new NetMessage
                {
                    Type = "welcome",
                    PlayerId = playerId,
                    Name = LocalName,
                    Players = GetPlayers().ToList()
                });

                await BroadcastLobbyAsync();

                while (!_cts.IsCancellationRequested)
                {
                    string? line = await reader.ReadLineAsync(_cts.Token);
                    if (line is null)
                    {
                        break;
                    }

                    NetMessage? message = NetJson.Deserialize(line);
                    if (message is null)
                    {
                        continue;
                    }

                    message.PlayerId = connection.PlayerId;
                    MessageReceived?.Invoke(message);
                }
            }
            catch
            {
                // Обрыв соединения не должен ронять хост.
            }
            finally
            {
                int removedId = connection?.PlayerId ?? 0;
                bool removed = false;

                lock (_sync)
                {
                    if (connection is not null && _clients.Remove(connection))
                    {
                        removed = true;
                        _players.RemoveAll(p => p.Id == removedId);
                    }
                }

                try
                {
                    tcp.Close();
                }
                catch
                {
                }

                if (removed)
                {
                    await BroadcastLobbyAsync();
                    Disconnected?.Invoke($"Игрок {removedId + 1} отключился.");
                }
            }
        }

        public Task SendAsync(NetMessage message) => BroadcastAsync(message);

        public async Task BroadcastAsync(NetMessage message)
        {
            List<ClientConnection> clients;
            lock (_sync)
            {
                clients = _clients.ToList();
            }

            foreach (ClientConnection client in clients)
            {
                try
                {
                    await client.SendAsync(message);
                }
                catch
                {
                    // Клиент мог отключиться между отправками.
                }
            }
        }

        private async Task BroadcastLobbyAsync()
        {
            await BroadcastAsync(new NetMessage
            {
                Type = "lobby",
                Players = GetPlayers().ToList()
            });

            LobbyUpdated?.Invoke();
        }

        public void Dispose()
        {
            _cts.Cancel();

            try
            {
                _listener.Stop();
            }
            catch
            {
            }

            List<ClientConnection> clients;
            lock (_sync)
            {
                clients = _clients.ToList();
                _clients.Clear();
            }

            foreach (ClientConnection client in clients)
            {
                try
                {
                    client.Tcp.Close();
                }
                catch
                {
                }
            }
        }
    }
}
