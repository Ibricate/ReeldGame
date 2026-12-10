namespace ReeldGame.Models
{
    public interface IMeleeUnits
    {
        void LightAttack(Unit target);
        void HardAttack(Unit target);
    }

    public interface IShielderUnits
    {
        int Armor { get; set; }
    }
}
