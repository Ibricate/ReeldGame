namespace ReeldGame.Models
{
    public sealed class LevelInfo
    {
        public string Name { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string EnemyName { get; init; } = string.Empty;
        public int EnemyMaxHp { get; init; } = 60;

        public static LevelInfo ForestAmbush => new()
        {
            Name = "Лесная засада",
            Description = "Гоблин-разведчик перекрыл дорогу через лес.",
            EnemyName = "Гоблин-разведчик",
            EnemyMaxHp = 180
        };
    }
}
