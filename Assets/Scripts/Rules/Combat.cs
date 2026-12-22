using System;

namespace Solverde.Rules
{
    // Regras puras: este modulo nao enxerga a Unity e pode rodar igual num servidor.

    [Serializable]
    public class Stats
    {
        public int maxHp, attack, defense, accuracy, evasion;
        /// <summary>Chance de critico, de 0 a 1.</summary>
        public float critical;
        /// <summary>Segundos entre golpes.</summary>
        public float interval;
        public float range;
        /// <summary>Parte da vida maxima recuperada por segundo fora de combate.</summary>
        public float regen;
    }

    /// <summary>Sorteio de 0 (incluso) a 1 (excluso). Testes fornecem valores fixos.</summary>
    public interface IDice { float Roll(); }

    public class Dice : IDice
    {
        private readonly Random random;
        public Dice(int seed) => random = new Random(seed);
        public float Roll() => (float)random.NextDouble();
    }

    public readonly struct HitResult
    {
        public readonly bool Landed, Critical, Killed;
        public readonly int Damage;
        public HitResult(bool landed, bool critical, int damage, bool killed) { Landed = landed; Critical = critical; Damage = damage; Killed = killed; }
    }

    public static class CombatRules
    {
        public const float CriticalPower = 1.5f, Spread = 0.15f, CalmSeconds = 4f, PotionSeconds = 1f;
        /// <summary>O golpe mais rapido possivel: a animacao de ataque precisa caber no intervalo.</summary>
        public const float FastestStrike = 0.55f;

        public static float HitChance(Stats attacker, Stats target) => Math.Max(0.1f, Math.Min(0.98f, 0.85f + (attacker.accuracy - target.evasion) * 0.01f));

        /// <summary>Critico nunca erra e ignora a defesa.</summary>
        public static int Damage(Stats attacker, Stats target, bool critical, float roll)
        {
            float power = attacker.attack * (1f - Spread + 2f * Spread * roll);
            return Math.Max(1, (int)Math.Round(critical ? power * CriticalPower : power - target.defense));
        }
    }

    /// <summary>Vida, ritmo de ataque e recuperacao de um combatente.</summary>
    public class Fighter
    {
        public Stats Stats { get; private set; }
        public int Hp { get; private set; }
        public bool Dead => Hp <= 0;
        public bool Ready => !Dead && cooldown <= 0f;
        private float cooldown, calm = CombatRules.CalmSeconds, healing, potion;

        public Fighter(Stats stats, int hp = -1) { Stats = stats; Hp = hp <= 0 ? stats.maxHp : Math.Min(hp, stats.maxHp); }

        public void Tick(float seconds)
        {
            if (Dead) return;
            cooldown = Math.Max(0f, cooldown - seconds);
            potion = Math.Max(0f, potion - seconds);
            calm += seconds;
            if (calm < CombatRules.CalmSeconds || Hp >= Stats.maxHp || Stats.regen <= 0f) { healing = 0f; return; }
            healing += Stats.maxHp * Stats.regen * seconds;
            int whole = (int)healing;
            healing -= whole;
            Hp = Math.Min(Stats.maxHp, Hp + whole);
        }

        /// <summary>Inicia o golpe: gasta o intervalo de ataque. O dano sai em <see cref="Strike"/>, no momento do impacto.</summary>
        public bool TryBegin()
        {
            if (!Ready) return false;
            cooldown = Stats.interval;
            calm = 0f;
            return true;
        }

        public HitResult Strike(Fighter target, IDice dice)
        {
            if (Dead || target.Dead) return default;
            target.calm = 0f;
            bool critical = dice.Roll() < Stats.critical;
            if (!critical && dice.Roll() >= CombatRules.HitChance(Stats, target.Stats)) return default;
            int damage = CombatRules.Damage(Stats, target.Stats, critical, dice.Roll());
            target.Hp = Math.Max(0, target.Hp - damage);
            return new HitResult(true, critical, damage, target.Dead);
        }

        /// <summary>Novos atributos (nivel ou equipamento) sem mudar a vida atual, salvo se passar do maximo.</summary>
        public void Retune(Stats stats) { Stats = stats; Hp = Math.Min(Hp, stats.maxHp); }

        public bool CanHeal => !Dead && potion <= 0f && Hp < Stats.maxHp;

        /// <summary>Pocao ou comida. Devolve quanto curou; 0 = nao usou.</summary>
        public int Heal(int amount)
        {
            if (!CanHeal || amount <= 0) return 0;
            int healed = Math.Min(amount, Stats.maxHp - Hp);
            Hp += healed;
            potion = CombatRules.PotionSeconds;
            return healed;
        }

        public void Restore() { if (!Dead) Hp = Stats.maxHp; }
    }
}
