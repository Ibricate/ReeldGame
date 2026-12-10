namespace ReeldGame.Models
{
    public sealed class PlayerInfo
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;

        public PlayerInfo()
        {
        }

        public PlayerInfo(int id, string name)
        {
            Id = id;
            Name = name;
        }
    }
}
