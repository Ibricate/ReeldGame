using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace ReeldGame.Models
{
    public sealed class CharacterInfo
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public int MaxHp { get; init; }
        public int Damage { get; init; }
        public Brush Brush { get; init; } = Brushes.DodgerBlue;

        /// <summary>
        /// Иконка персонажа: Resources/Units/{Id}.png по правилам UnitTexture.
        /// </summary>
        public ImageSource? Icon => ReeldGame.UnitTexture.GetPlayerImage(Id);

        public string StatsText => $"HP: {MaxHp}   Урон: {Damage}";

        public static CharacterInfo Knight { get; } = new()
        {
            Id = "knight",
            Name = "Рыцарь",
            Description = "Универсальный боец: надёжный запас здоровья и средний урон.",
            MaxHp = 120,
            Damage = 20,
            Brush = CreateBrush(0x4F, 0xA3, 0xFF)
        };

        public static CharacterInfo Paladin { get; } = new()
        {
            Id = "paladin",
            Name = "Паладин",
            Description = "Тяжёлый танк: больше всех здоровья, но бьёт слабее остальных.",
            MaxHp = 200,
            Damage = 15,
            Brush = CreateBrush(0xF2, 0xC1, 0x4E)
        };

        public static CharacterInfo Assassin { get; } = new()
        {
            Id = "assassin",
            Name = "Ассасин",
            Description = "Стеклянная пушка: мало здоровья, зато самый высокий урон.",
            MaxHp = 90,
            Damage = 30,
            Brush = CreateBrush(0xA8, 0x6C, 0xD6)
        };

        public static IReadOnlyList<CharacterInfo> All { get; } = new List<CharacterInfo>
        {
            Knight,
            Paladin,
            Assassin
        };

        public PlayerCharacter CreateUnit() => new(this);

        public static CharacterInfo FindById(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return Knight;
            }

            foreach (CharacterInfo character in All)
            {
                if (string.Equals(character.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return character;
                }
            }

            return Knight;
        }

        private static Brush CreateBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }
    }
}
