using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ReeldGame.Models;

namespace ReeldGame.Networking
{
    public sealed class MultiplayerClient : IMultiplayerSession
    {
        private readonly object _sync = new();
        private readonly SemaphoreSlim _writeLock = new(1, 1);
        private readonly CancellationTokenSource _cts = new();
        private readonly TaskCompletionSource<bool> _welcome =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private TcpClient? _tcp;
        private StreamReader? _reader;
        private StreamWriter? _writer;
        private List<NetPlayerState> _players = new();
        private bool _disposed;
        private readonly CharacterInfo _character;

        public MultiplayerClient(string name, CharacterInfo character)
        {
            LocalName = name;
            _character = character;
        }

        public int LocalPlayerId { get; private set; } = -1;
        public string LocalName { get; }
        public bool IsHost => false;

        public event Action? LobbyUpdated;
        public event Action<NetMessage>? MessageReceived;
        public event Action<string>? Disconnected;

        public async Task ConnectAsync(string host, int port)
        {
            _tcp = new TcpClient();

            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
            {
                await _tcp.ConnectAsync(host, port, timeout.Token);
            }

            NetworkStream stream = _tcp.GetStream();
            _reader = new StreamReader(stream, new UTF8Encoding(false));
            _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };

            await SendAsync(new NetMessage { Type = "hello", Name = LocalName, CharacterId = _character.Id });
            _ = ReadLoopAsync();

            Task completed = await Task.WhenAny(_welcome.Task, Task.Delay(TimeSpan.FromSeconds(5)));

            if (completed != _welcome.Task)
            {
                throw new TimeoutException("Хост не ответил. Проверьте IP и что игра хоста запущена.");
            }

            await _welcome.Task;
        }

        private async Task ReadLoopAsync()
        {
            bool welcomed = false;

            try
            {
                while (!_cts.IsCancellationRequested)
                {
                    string? line = await _reader!.ReadLineAsync(_cts.Token);
                    if (line is null)
                    {
                        break;
                    }

                    NetMessage? message = NetJson.Deserialize(line);
                    if (message is null)
                    {
                        continue;
                    }

                    switch (message.Type)
                    {
                        case "welcome":
                            LocalPlayerId = message.PlayerId;
                            lock (_sync)
                            {
                                _players = message.Players ?? new List<NetPlayerState>();
                            }

                            welcomed = true;
                            _welcome.TrySetResult(true);
                            LobbyUpdated?.Invoke();
                            break;

                        case "lobby":
                            lock (_sync)
                            {
                                _players = message.Players ?? new List<NetPlayerState>();
                            }

                            LobbyUpdated?.Invoke();
                            break;

                        case "error":
                            string error = message.Text ?? "Не удалось подключиться к игре.";
                            if (!welcomed)
                            {
                                _welcome.TrySetException(new InvalidOperationException(error));
                            }
                            else
                            {
                                Disconnected?.Invoke(error);
                            }

                            return;

                        default:
                            MessageReceived?.Invoke(message);
                            break;
                    }
                }
            }
            catch
            {
                // Ниже сообщим об обрыве соединения.
            }
            finally
            {
                if (!welcomed)
                {
                    _welcome.TrySetException(new IOException("Соединение с хостом было закрыто."));
                }
                else if (!_disposed)
                {
                    Disconnected?.Invoke("Соединение с хостом потеряно.");
                }
            }
        }

        public IReadOnlyList<NetPlayerState> GetPlayers()
        {
            lock (_sync)
            {
                return _players.Select(p => p.Clone()).ToList();
            }
        }

        public async Task SendAsync(NetMessage message)
        {
            StreamWriter? writer = _writer;
            if (writer is null)
            {
                return;
            }

            await _writeLock.WaitAsync();
            try
            {
                await writer.WriteLineAsync(NetJson.Serialize(message));
                await writer.FlushAsync();
            }
            catch
            {
                // Обрыв обрабатывается в цикле чтения.
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _cts.Cancel();

            try
            {
                _tcp?.Close();
            }
            catch
            {
            }
        }
    }
}
