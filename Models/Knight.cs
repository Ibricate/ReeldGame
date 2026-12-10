namespace ReeldGame.Models
{
    // Один класс персонажа из SimpleCardGameRpo_24_1-test.
    public sealed class Knight : Unit, IMeleeUnits, IShielderUnits
    {
        public int Armor { get; set; }

        public Knight(int maxHp = 120, int baseDamage = 20)
            : base(maxHp, maxHp, "Рыцарь", baseDamage)
        {
            Armor = 15;
        }

        public int LightDamage => BaseDamage;
        public int HeavyDamage => BaseDamage * 2;

        public override void BaseAttack(Unit target) => LightAttack(target);

        public void LightAttack(Unit target)
        {
            target.TakeDamage(LightDamage);
        }

        public void HardAttack(Unit target)
        {
            target.TakeDamage(HeavyDamage);
        }
    }
}
