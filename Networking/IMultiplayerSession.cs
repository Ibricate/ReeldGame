using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ReeldGame.Networking
{
    public interface IMultiplayerSession : IDisposable
    {
        int LocalPlayerId { get; }
        string LocalName { get; }
        bool IsHost { get; }

        IReadOnlyList<NetPlayerState> GetPlayers();

        event Action? LobbyUpdated;
        event Action<NetMessage>? MessageReceived;
        event Action<string>? Disconnected;

        Task SendAsync(NetMessage message);
    }
}
