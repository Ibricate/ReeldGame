namespace ReeldGame.Models
{
    public sealed class PlayerCharacter : Unit
    {
        public CharacterInfo Info { get; }

        public PlayerCharacter(CharacterInfo info)
            : base(info.MaxHp, info.MaxHp, info.Name, info.Damage)
        {
            Info = info;
        }

        public override void BaseAttack(Unit target)
        {
            target.TakeDamage(BaseDamage);
        }
    }
}
