using System;
using System.Collections.Generic;

namespace ReeldGame.Models
{
    public sealed class LevelInfo
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string EnemyName { get; init; } = string.Empty;
        public int EnemyMaxHp { get; init; } = 60;
        public int EnemyDamage { get; init; } = 20;
        public double EnemySpeed { get; init; } = 2.0;

        // Все уровни игры — вот сюда добавляешь новые.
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
            EnemySpeed = 2.0
        };

        public static LevelInfo StoneCave => new()
        {
            Id = "stone-cave",
            Name = "Каменная пещера",
            Description = "В глубине пещеры ждёт тролль.",
            EnemyName = "Пещерный тролль",
            EnemyMaxHp = 260,
            EnemyDamage = 25,
            EnemySpeed = 1.6
        };

        public static LevelInfo RuinedCastle => new()
        {
            Id = "ruined-castle",
            Name = "Разрушенный замок",
            Description = "Последний страж замка не пропустит героя.",
            EnemyName = "Страж замка",
            EnemyMaxHp = 340,
            EnemyDamage = 30,
            EnemySpeed = 2.4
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
    }
}