namespace ReeldGame.Models
{
    public sealed class Enemy : Unit
    {
        public Enemy(string type, int maxHp, int baseDamage)
            : base(maxHp, maxHp, type, baseDamage)
        {
        }

        public override void BaseAttack(Unit target)
        {
            target.TakeDamage(BaseDamage);
        }
    }
}
