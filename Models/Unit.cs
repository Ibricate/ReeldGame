using System;

namespace ReeldGame.Models
{
    // Базовый класс взят из SimpleCardGameRpo_24_1-test и адаптирован под WPF.
    public abstract class Unit
    {
        public int MaxHp { get; private set; }
        public int CurrentHp { get; protected set; }
        public string Type { get; private set; }
        public int BaseDamage { get; private set; }
        public bool IsAlive { get; protected set; }

        protected Unit(int maxHp, int currentHp, string type, int baseDamage)
        {
            MaxHp = maxHp;
            CurrentHp = currentHp;
            Type = type;
            BaseDamage = baseDamage;
            IsAlive = true;
        }

        public abstract void BaseAttack(Unit target);

        public void TakeDamage(int value)
        {
            if (!IsAlive || value < 0)
            {
                return;
            }

            CurrentHp = Math.Max(0, CurrentHp - value);
            if (CurrentHp == 0)
            {
                IsAlive = false;
            }
        }

        public void RestoreFullHealth()
        {
            CurrentHp = MaxHp;
            IsAlive = true;
        }

        public void SetHealth(int value)
        {
            CurrentHp = Math.Clamp(value, 0, MaxHp);
            IsAlive = CurrentHp > 0;
        }
    }
}
