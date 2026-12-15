using System.Collections.Generic;
using System.Text.Json;

namespace ReeldGame.Networking
{
    public sealed class NetPlayerState
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CharacterId { get; set; } = "knight";
        public double X { get; set; }
        public double Y { get; set; }
        public int Hp { get; set; } = 120;
        public int MaxHp { get; set; } = 120;
        public bool Alive { get; set; } = true;
        public bool IsHost { get; set; }

        public NetPlayerState Clone() => (NetPlayerState)MemberwiseClone();
    }

    public sealed class NetPickupState
    {
        public int Id { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public bool Active { get; set; } = true;
    }

    public sealed class NetMessage
    {
        public string Type { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string? CharacterId { get; set; }
        public string? Text { get; set; }
        public int PlayerId { get; set; }
        public List<NetPlayerState>? Players { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double EnemyX { get; set; }
        public double EnemyY { get; set; }
        public int EnemyHp { get; set; }
        public int EnemyMaxHp { get; set; }
        public string? EnemyName { get; set; }
        public int EnemyDamage { get; set; }
        public double EnemySpeed { get; set; }
        public string? LevelId { get; set; }
        public List<NetPickupState>? Pickups { get; set; }
        public bool Victory { get; set; }
        public bool Defeat { get; set; }
    }

    public static class NetJson
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public static string Serialize(NetMessage message) => JsonSerializer.Serialize(message, Options);

        public static NetMessage? Deserialize(string? line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<NetMessage>(line, Options);
            }
            catch
            {
                return null;
            }
        }
    }
}