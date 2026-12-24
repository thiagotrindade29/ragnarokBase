using System;
using System.Collections.Generic;
using System.Linq;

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
        /// <summary>Luta de longe: o golpe vira uma flecha que voa ate o alvo.</summary>
        public bool Ranged => range > 2f;
        /// <summary>Parte da vida maxima recuperada por segundo fora de combate.</summary>
        public float regen;
        /// <summary>Energia para habilidades e quanto dela volta por segundo, tambem em combate.</summary>
        public int maxEnergy;
        public float energyRegen;
        /// <summary>Vida que volta a cada pulso para quem esta parado, e a parte dela que vale ao andar.</summary>
        public int pulse;
        public float stride;
        /// <summary>Quantas vezes mais rapido se descansa sentado; 0 = ainda nao sabe se sentar.</summary>
        public float rest;
        /// <summary>Elemento dos golpes e do corpo (ver <see cref="Elements"/>). Vazio = neutro.</summary>
        public string element;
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
        public const float CriticalPower = 1.5f, Spread = 0.15f, CalmSeconds = 4f, PotionSeconds = 1f, PulseSeconds = 8f;
        /// <summary>O golpe mais rapido possivel: a animacao de ataque precisa caber no intervalo.</summary>
        public const float FastestStrike = 0.55f;

        public static float HitChance(Stats attacker, Stats target, float aim = 0f) => Math.Max(0.1f, Math.Min(0.98f, 0.85f + (attacker.accuracy - target.evasion) * 0.01f + aim));

        /// <summary>Critico nunca erra e ignora a defesa. skill multiplica o ataque; through e a parte do dano que passa por posturas e brados; armor, a parte da defesa que ainda vale.</summary>
        public static int Damage(Stats attacker, Stats target, bool critical, float roll, float skill = 1f, float through = 1f, float armor = 1f)
        {
            float power = attacker.attack * skill * (1f - Spread + 2f * Spread * roll);
            return Math.Max(1, (int)Math.Round((critical ? power * CriticalPower : power - target.defense * armor) * through * Elements.Rate(attacker.element, target.element)));
        }
    }

    /// <summary>Vida, energia, ritmo de ataque, efeitos e recuperacao de um combatente.</summary>
    public class Fighter
    {
        public Stats Stats { get; private set; }
        public int Hp { get; private set; }
        public bool Dead => Hp <= 0;
        public bool Ready => !Dead && cooldown <= 0f && !Stunned;
        private float cooldown, calm = CombatRules.CalmSeconds, healing, potion, pulse;

        /// <summary>Andando ou sentado: quem controla o corpo informa. Muda como a vida volta.</summary>
        public bool Walking { get; set; }
        public bool Seated { get; set; }
        /// <summary>Chefe: nao fica atordoado, nao tropeca e so se irrita com uma provocacao.</summary>
        public bool Boss { get; set; }
        public bool Stunned => effects.Count > 0 && effects.Any(e => e.Stun);
        public bool Steady => Boss || effects.Count > 0 && effects.Any(e => e.Steady);
        public bool Hidden => effects.Count > 0 && effects.Any(e => e.Hide);
        public bool Poisoned => effects.Count > 0 && effects.Any(e => e.Drain > 0f);
        /// <summary>Ate quantos tiles enxerga quem esta de tocaia; 0 = nao enxerga.</summary>
        public float Keen => effects.Count > 0 ? effects.Max(e => e.Reveal) : 0f;
        /// <summary>Peconha dos golpes comuns, com chance propria. Nulo = nao tem.</summary>
        public MobSkill Venom { get; set; }
        /// <summary>Um pulso devolveu esta vida agora.</summary>
        public event Action<int> Pulsed;

        public float Energy { get; private set; }
        public IReadOnlyList<Effect> Effects => effects;
        /// <summary>O veneno tirou esta vida agora.</summary>
        public event Action<int> Bled;
        private readonly List<Effect> effects = new List<Effect>();
        private readonly Dictionary<string, float> resting = new Dictionary<string, float>(); // segundos ate cada habilidade voltar

        public Fighter(Stats stats, int hp = -1, float energy = -1f)
        {
            Stats = stats;
            Hp = hp <= 0 ? stats.maxHp : Math.Min(hp, stats.maxHp);
            Energy = energy < 0f ? stats.maxEnergy : Math.Min(energy, stats.maxEnergy);
        }

        public void Tick(float seconds)
        {
            if (Dead) return;
            cooldown = Math.Max(0f, cooldown - seconds);
            potion = Math.Max(0f, potion - seconds);
            calm += seconds;
            float ease = Seated && Stats.rest > 0f ? Stats.rest : 1f;
            Energy = Math.Min(Stats.maxEnergy, Energy + Stats.energyRegen * ease * seconds);
            if (resting.Count > 0) foreach (string id in resting.Keys.ToArray()) if ((resting[id] -= seconds) <= 0f) resting.Remove(id);
            for (int i = effects.Count - 1; i >= 0; i--) if (effects[i].Drain > 0f) Bleed(effects[i], seconds);
            for (int i = effects.Count - 1; i >= 0; i--) if ((effects[i].Left -= seconds) <= 0f) effects.RemoveAt(i);
            Pulse(seconds);
            if (calm < CombatRules.CalmSeconds || Hp >= Stats.maxHp || Stats.regen <= 0f) { healing = 0f; return; }
            healing += Stats.maxHp * Stats.regen * ease * seconds;
            int whole = (int)healing;
            healing -= whole;
            Hp = Math.Min(Stats.maxHp, Hp + whole);
        }

        /// <summary>O folego volta em pulsos. A contagem so anda com vida a recuperar e, ao andar, para quem aprendeu a marchar.</summary>
        private void Pulse(float seconds)
        {
            int amount = (int)Math.Round(Stats.pulse * (Walking ? Stats.stride : 1f));
            if (amount <= 0 || Hp >= Stats.maxHp || (pulse += seconds) < CombatRules.PulseSeconds) return;
            pulse = 0f;
            amount = Math.Min(amount, Stats.maxHp - Hp);
            Hp += amount;
            Pulsed?.Invoke(amount);
        }

        /// <summary>O veneno enfraquece, mas nunca derruba: para em 1 de vida.</summary>
        private void Bleed(Effect e, float seconds)
        {
            if ((e.Next -= seconds) > 1e-3f) return;
            e.Next += e.Every;
            calm = 0f;
            int lost = Math.Min(Hp - 1, Math.Max(1, (int)Math.Round(Stats.maxHp * e.Drain)));
            if (lost <= 0) return;
            Hp -= lost;
            Bled?.Invoke(lost);
        }

        /// <summary>Inicia o golpe: gasta o intervalo de ataque. O dano sai em <see cref="Strike"/>, no momento do impacto.</summary>
        public bool TryBegin()
        {
            if (!Ready) return false;
            cooldown = Stats.interval / (1f + effects.Sum(e => e.Haste));
            calm = 0f;
            return true;
        }

        // ---------- habilidades
        public float Resting(string skill) => resting.TryGetValue(skill, out float left) ? left : 0f;
        public Refusal CanCast(string skill, SkillRank rank) => Dead ? Refusal.NotUsable : Resting(skill) > 0f ? Refusal.SkillResting : Energy < rank.energy ? Refusal.NoEnergy : Refusal.None;

        /// <summary>Gasta energia, inicia a recarga e ocupa o lugar de um golpe. O efeito sai no momento do impacto.</summary>
        public bool TryCast(SkillDef skill, SkillRank rank)
        {
            if (!skill.Active || !Ready || CanCast(skill.id, rank) != Refusal.None) return false;
            Energy -= rank.energy;
            resting[skill.id] = rank.cooldown;
            cooldown = Stats.interval;
            if (skill.Offensive) calm = 0f;
            return true;
        }

        /// <summary>Curativo: devolve vida sem passar pela espera das pocoes.</summary>
        public int Mend(int amount) { if (Dead) return 0; int healed = Math.Min(amount, Stats.maxHp - Hp); Hp += healed; return healed; }

        /// <summary>Poe um efeito passageiro; repetir o mesmo recomeca a contagem.</summary>
        public void Apply(Effect e) { if (Dead) return; effects.RemoveAll(o => o.Id == e.Id); effects.Add(e); }

        /// <summary>Encerra um efeito antes da hora, como a Guarda de quem tirou o escudo.</summary>
        public void End(string effect) => effects.RemoveAll(e => e.Id == effect);

        /// <summary>Antidoto: tira so o veneno.</summary>
        public void Cure() => effects.RemoveAll(e => e.Drain > 0f);

        /// <summary>Quebra a couraca passageira. E o que a Afronta faz com um chefe.</summary>
        public void Soften() => effects.RemoveAll(e => e.Harden > 0f);

        /// <summary>Tira todos os efeitos, bons e ruins.</summary>
        public void Cleanse() => effects.Clear();

        /// <summary>Quanto do dano passa pelos brados que ele ouviu e pelas posturas do alvo.</summary>
        private float Through(Fighter target) => effects.Aggregate(1f, (p, e) => p * (1f - e.Weaken)) * target.effects.Aggregate(1f, (p, e) => p * (1f - e.Guard));

        private float Fury => 1f + effects.Sum(e => e.Rage);
        public float Armor => effects.Aggregate(1f, (p, e) => p * (1f - e.Sunder) * (1f + e.Harden));

        /// <summary>Tira a vida e gasta as posturas que aguentam um numero de golpes.</summary>
        private void Suffer(int damage)
        {
            Hp = Math.Max(0, Hp - damage);
            for (int i = effects.Count - 1; i >= 0; i--) if (effects[i].Hits > 0 && --effects[i].Hits == 0) effects.RemoveAt(i);
        }

        /// <summary>Magia de area: nao erra nem da critico, mas a defesa, a guarda e o brado valem.</summary>
        public HitResult Blast(Fighter target, IDice dice, float power)
        {
            if (Dead || target.Dead) return default;
            target.calm = 0f;
            float ward = target.effects.Aggregate(1f, (p, e) => p * (1f - e.Ward));
            int damage = CombatRules.Damage(Stats, target.Stats, false, dice.Roll(), power * Fury, Through(target) * ward, target.Armor);
            target.Suffer(damage);
            return new HitResult(true, false, damage, target.Dead);
        }

        /// <summary>Golpe de habilidade: alem da potencia, mira melhor e pode atordoar.</summary>
        public HitResult Strike(Fighter target, IDice dice, SkillDef skill, SkillRank rank)
        {
            HitResult hit = Strike(target, dice, rank.power, rank.aim);
            if (hit.Landed && !hit.Killed && !target.Boss && rank.stun > 0f && dice.Roll() < rank.stun) target.Apply(new Effect(skill.id, rank.stunSeconds, false));
            return hit;
        }

        /// <summary>Um golpe comum (power 1) ou de habilidade.</summary>
        public HitResult Strike(Fighter target, IDice dice, float power = 1f, float aim = 0f)
        {
            if (Dead || target.Dead) return default;
            HitResult hit = target.Take(Aim(target, dice, power, aim));
            if (Venom != null && hit.Landed && !hit.Killed && dice.Roll() < Venom.chance) target.Apply(new Effect(Venom));
            return hit;
        }

        /// <summary>O que uma magia de monstro faz com quem estava na area, alem do empurrao, que e do corpo.</summary>
        public HitResult Afflict(Fighter target, IDice dice, MobSkill skill)
        {
            HitResult hit = skill.power > 0f ? Blast(target, dice, skill.power) : default;
            if (skill.poison > 0f) target.Apply(new Effect(skill));
            if (skill.stun > 0f && !target.Boss) target.Apply(new Effect(skill.id, skill.stun, false));
            return hit;
        }

        /// <summary>Resolve um golpe sem tirar a vida ainda. O tiro e decidido quando a flecha sai; <see cref="Take"/> vale quando ela chega.</summary>
        public HitResult Aim(Fighter target, IDice dice, float power = 1f, float aim = 0f)
        {
            if (Dead || target.Dead) return default;
            target.calm = 0f;
            bool critical = dice.Roll() < Stats.critical;
            if (!critical && dice.Roll() >= CombatRules.HitChance(Stats, target.Stats, aim + effects.Sum(e => e.Aim))) return default;
            return new HitResult(true, critical, CombatRules.Damage(Stats, target.Stats, critical, dice.Roll(), power * Fury, Through(target), target.Armor), false);
        }

        /// <summary>Recebe um golpe ja resolvido.</summary>
        public HitResult Take(HitResult hit)
        {
            if (Dead || !hit.Landed) return default;
            calm = 0f;
            Suffer(hit.Damage);
            return new HitResult(true, hit.Critical, hit.Damage, Dead);
        }

        /// <summary>Novos atributos (nivel ou equipamento) sem mudar a vida atual, salvo se passar do maximo.</summary>
        public void Retune(Stats stats) { Stats = stats; Hp = Math.Min(Hp, stats.maxHp); Energy = Math.Min(Energy, stats.maxEnergy); }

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

        public void Restore() { if (Dead) return; Hp = Stats.maxHp; Energy = Stats.maxEnergy; }
    }
}
