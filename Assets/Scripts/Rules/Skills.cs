using System;
using System.Collections.Generic;
using System.Linq;

namespace Solverde.Rules
{
    /// <summary>Como uma habilidade funciona.</summary>
    public static class SkillUse
    {
        /// <summary>Golpe em um inimigo, golpe em volta, postura no proprio corpo, brado nos inimigos em volta e efeito permanente.</summary>
        public const string Strike = "golpe", Spin = "volta", Stance = "postura", Shout = "brado", Passive = "passiva";
        public static readonly string[] All = { Strike, Spin, Stance, Shout, Passive };
    }

    /// <summary>Numeros de um grau da habilidade. Zero = nao se aplica.</summary>
    [Serializable]
    public class SkillRank
    {
        public int energy;
        /// <summary>Segundos ate poder usar de novo.</summary>
        public float cooldown;
        /// <summary>Multiplica o ataque antes de descontar a defesa.</summary>
        public float power;
        /// <summary>Duracao da postura ou do brado.</summary>
        public float seconds;
        /// <summary>Parte do dano que deixa de receber (postura) ou de causar (inimigo que ouviu o brado).</summary>
        public float guard, weaken;
        /// <summary>Passiva: parte da vida e energia a mais por segundo.</summary>
        public float regen, energyRegen;
    }

    /// <summary>Uma habilidade, inteira em dados: Resources/Data/skills.json.</summary>
    [Serializable]
    public class SkillDef
    {
        public string id, name, text, use;
        /// <summary>Nivel do personagem para aprender.</summary>
        public int level;
        /// <summary>Habilidade exigida antes desta e em que grau.</summary>
        public string needs;
        public int needsRank;
        /// <summary>Lugar do corpo que precisa ter uma peca (ItemKind), como o escudo.</summary>
        public string wears;
        /// <summary>Alcance em volta do personagem, em quadros.</summary>
        public float radius;
        public SkillRank[] ranks;

        public bool Active => use != SkillUse.Passive;
        public bool Offensive => use == SkillUse.Strike || use == SkillUse.Spin;
    }

    /// <summary>Efeito passageiro sobre um combatente.</summary>
    public class Effect
    {
        public readonly string Id;
        public readonly float Total, Guard, Weaken;
        /// <summary>Veneno (parte da vida a cada Every segundos) e pressa nos golpes.</summary>
        public readonly float Drain, Every, Haste;
        public float Left { get; internal set; }
        internal float Next;
        public Effect(string id, SkillRank r) { Id = id; Total = Left = r.seconds; Guard = r.guard; Weaken = r.weaken; }
        public Effect(MobSkill s) { Id = s.id; Total = Left = s.seconds; Drain = s.poison; Every = Next = s.every; Haste = s.haste; }
    }

    /// <summary>Habilidades aprendidas por um personagem.</summary>
    public class SkillBook
    {
        private readonly Dictionary<string, SkillDef> known; // as da classe
        private readonly Dictionary<string, int> ranks = new Dictionary<string, int>();

        public IReadOnlyList<SkillDef> All { get; }
        public int Spent => ranks.Values.Sum();
        public IEnumerable<AttributeValue> Saved => ranks.Select(r => new AttributeValue { id = r.Key, value = r.Value });

        public SkillBook(IReadOnlyList<SkillDef> skills) { All = skills; known = skills.ToDictionary(s => s.id); }

        public int RankOf(string id) => id != null && ranks.TryGetValue(id, out int n) ? n : 0;
        /// <summary>Numeros do grau atual; nulo se ainda nao aprendeu.</summary>
        public SkillRank Current(SkillDef s) => RankOf(s.id) == 0 ? null : s.ranks[RankOf(s.id) - 1];

        public Refusal CanLearn(string id, int level, int points)
        {
            if (id == null || !known.TryGetValue(id, out SkillDef s)) return Refusal.UnknownSkill;
            if (RankOf(id) >= s.ranks.Length) return Refusal.SkillAtMax;
            if (level < s.level) return Refusal.LevelTooLow;
            if (!string.IsNullOrEmpty(s.needs) && RankOf(s.needs) < s.needsRank) return Refusal.NeedsSkill;
            return points > 0 ? Refusal.None : Refusal.NoSkillPoints;
        }

        internal void Learn(string id) => ranks[id] = RankOf(id) + 1;

        /// <summary>
        /// Refaz o aprendizado gravado, grau por grau e na ordem que as regras atuais aceitam.
        /// O que nao for mais possivel volta como ponto livre.
        /// </summary>
        internal void Relearn(IEnumerable<AttributeValue> saved, int level, int points)
        {
            var wanted = (saved ?? Enumerable.Empty<AttributeValue>()).Where(v => v?.id != null && known.ContainsKey(v.id)).GroupBy(v => v.id).ToDictionary(g => g.Key, g => g.Max(v => v.value));
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (SkillDef s in All)
                    while (wanted.TryGetValue(s.id, out int goal) && RankOf(s.id) < goal && CanLearn(s.id, level, points - Spent) == Refusal.None) { Learn(s.id); moved = true; }
            }
        }
    }
}
