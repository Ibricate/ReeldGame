using System;
using System.Collections.Generic;

namespace ReeldGame.Models
{
    public sealed class PointInfo
    {
        public double X { get; init; }
        public double Y { get; init; }
    }

    public sealed class LevelInfo
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string EnemyName { get; init; } = string.Empty;
        public int EnemyMaxHp { get; init; } = 60;
        public int EnemyDamage { get; init; } = 20;
        public double EnemySpeed { get; init; } = 2.0;

        public IReadOnlyList<ObstacleInfo> Obstacles { get; init; } = new List<ObstacleInfo>();
        public IReadOnlyList<PointInfo> HealthPickups { get; init; } = new List<PointInfo>();

        // Все уровни игры
        public static IReadOnlyList<LevelInfo> All { get; } = new List<LevelInfo>
        {
            ForestAmbush,
            StoneCave,
            RuinedCastle
        };

        public static LevelInfo ForestAmbush => new()
        {
            Id = "forest-ambush",
            Name = "Лесная засада",
            Description = "Гоблин-разведчик перекрыл дорогу через лес.",
            EnemyName = "Гоблин-разведчик",
            EnemyMaxHp = 180,
            EnemyDamage = 20,
            EnemySpeed = 2.0,
            Obstacles = new List<ObstacleInfo>
            {
                new() { X = 0.30, Y = 0.08, Width = 0.06, Height = 0.34 },

                new() { X = 0.52, Y = 0.56, Width = 0.26, Height = 0.06 },

                new() { X = 0.70, Y = 0.78, Width = 0.16, Height = 0.05 }
            },
            HealthPickups = new List<PointInfo>
            {
                new() { X = 0.15, Y = 0.75 },
                new() { X = 0.55, Y = 0.20 },
                new() { X = 0.82, Y = 0.35 }
            }
        };

        public static LevelInfo StoneCave => new()
        {
            Id = "stone-cave",
            Name = "Каменная пещера",
            Description = "В глубине пещеры ждёт тролль.",
            EnemyName = "Пещерный тролль",
            EnemyMaxHp = 260,
            EnemyDamage = 25,
            EnemySpeed = 1.6,
            Obstacles = new List<ObstacleInfo>
            {
                new() { X = 0.24, Y = 0.58, Width = 0.10, Height = 0.30 },

                new() { X = 0.46, Y = 0.10, Width = 0.09, Height = 0.28 },

                new() { X = 0.66, Y = 0.62, Width = 0.13, Height = 0.22 }
            },
            HealthPickups = new List<PointInfo>
            {
                new() { X = 0.12, Y = 0.20 },
                new() { X = 0.58, Y = 0.45 },
                new() { X = 0.82, Y = 0.15 }
            }
        };

        public static LevelInfo RuinedCastle => new()
        {
            Id = "ruined-castle",
            Name = "Разрушенный замок",
            Description = "Последний страж замка не пропустит героя.",
            EnemyName = "Страж замка",
            EnemyMaxHp = 340,
            EnemyDamage = 30,
            EnemySpeed = 2.4,
            Obstacles = new List<ObstacleInfo>
            {
                new() { X = 0.34, Y = 0.00, Width = 0.06, Height = 0.40 },
                new() { X = 0.34, Y = 0.58, Width = 0.06, Height = 0.42 },

                new() { X = 0.58, Y = 0.24, Width = 0.22, Height = 0.06 },
                new() { X = 0.58, Y = 0.68, Width = 0.22, Height = 0.06 }
            },
            HealthPickups = new List<PointInfo>
            {
                new() { X = 0.15, Y = 0.20 },
                new() { X = 0.50, Y = 0.50 },
                new() { X = 0.82, Y = 0.45 }
            }
        };

        public static LevelInfo? FindById(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            foreach (LevelInfo level in All)
            {
                if (string.Equals(level.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return level;
                }
            }

            return null;
        }

        public static LevelInfo? FindNext(LevelInfo level)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Id, level.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return i + 1 < All.Count ? All[i + 1] : null;
                }
            }

            return null;
        }
    }
}