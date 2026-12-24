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
        /// <summary>Provocacao a distancia em um inimigo, curativo no proprio corpo e fingir que caiu.</summary>
        public const string Dare = "afronta", Mend = "cura", Feign = "fingir";
        /// <summary>Tiro em um inimigo, chuva de flechas em um lugar do chao e trabalho manual que rende itens.</summary>
        public const string Shot = "tiro", Rain = "chuva", Craft = "entalhe";
        public static readonly string[] All = { Strike, Spin, Stance, Shout, Passive, Dare, Mend, Feign, Shot, Rain, Craft };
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
        /// <summary>Passiva: ataque a mais com a arma certa (SkillDef.weapon).</summary>
        public int attack;
        /// <summary>Passiva: vida que volta em pulsos, mesmo em combate, para quem esta parado: um tanto fixo e uma parte do maximo.</summary>
        public int pulse;
        public float pulsePart;
        /// <summary>Passiva: quanto do pulso continua valendo ao andar, e quantas vezes mais rapido se descansa sentado.</summary>
        public float stride, rest;
        /// <summary>Golpe: chance a mais de acertar e chance de atordoar por stunSeconds.</summary>
        public float aim, stun, stunSeconds;
        /// <summary>Curativo: vida devolvida na hora.</summary>
        public int heal;
        /// <summary>Provocado: parte da defesa que perde e do ataque que ganha.</summary>
        public float sunder, rage;
        /// <summary>Postura: parte do dano de magia que deixa de receber; acaba depois de levar tantos golpes. Nada o faz tropecar.</summary>
        public float ward;
        public int hits;
        /// <summary>Postura: golpes mais rapidos (0.1 = 10%). Nela, aim vale para todo golpe.</summary>
        public float haste;
        /// <summary>Postura: ate quantos tiles enxerga quem esta de tocaia.</summary>
        public float reveal;
        /// <summary>Passiva: alcance do arco em tiles, chance de acertar e atributos a mais.</summary>
        public float range;
        public int accuracy;
        public AttributeValue[] attributes;
        /// <summary>Tiro: flechas que acertam o alvo. Tiro e chuva: flechas gastas. Chuva: quantos tiles empurra.</summary>
        public int shots, arrows;
        public float push;
    }

    /// <summary>Favor que ensina uma habilidade: quem pede, o que precisa receber e as falas.</summary>
    [Serializable]
    public class Favor
    {
        public string npc;
        public Stack[] needs;
        public string[] ask, thanks;
    }

    /// <summary>Uma habilidade, inteira em dados: Resources/Data/skills.json.</summary>
    [Serializable]
    public class SkillDef
    {
        public string id, name, text, use;
        /// <summary>Nivel de classe para aprender.</summary>
        public int level;
        /// <summary>Habilidade exigida antes desta e em que grau.</summary>
        public string needs;
        public int needsRank;
        /// <summary>Lugar do corpo que precisa ter uma peca (ItemKind), como o escudo.</summary>
        public string wears;
        /// <summary>Alcance em volta do personagem, em quadros. Na chuva, metade do lado do quadrado atingido.</summary>
        public float radius;
        /// <summary>Tipo de arma que a habilidade exige na mao (Item.type).</summary>
        public string weapon;
        /// <summary>Segundos de preparo; 0 = o de um golpe.</summary>
        public float cast;
        /// <summary>Trabalho manual: o que gasta e o que rende.</summary>
        public Recipe makes;
        /// <summary>Preenchido: nao custa ponto, vem em troca de um favor.</summary>
        public Favor favor;
        public SkillRank[] ranks;

        public bool Gift => !string.IsNullOrEmpty(favor?.npc); // o leitor de JSON da Unity cria o objeto mesmo sem o campo
        public bool Active => use != SkillUse.Passive;
        public bool Offensive => use == SkillUse.Strike || use == SkillUse.Spin || use == SkillUse.Shot || use == SkillUse.Rain;
    }

    /// <summary>Efeito passageiro sobre um combatente.</summary>
    public class Effect
    {
        public readonly string Id;
        public readonly float Total, Guard, Weaken;
        /// <summary>Veneno (parte da vida a cada Every segundos) e pressa nos golpes.</summary>
        public readonly float Drain, Every, Haste;
        /// <summary>Chance a mais de acertar.</summary>
        public readonly float Aim;
        /// <summary>Defesa perdida, ataque ganho e parte da magia que nao entra.</summary>
        public readonly float Sunder, Rage, Ward;
        /// <summary>Defesa ganha por um tempo, e ate onde revela quem esta de tocaia.</summary>
        public readonly float Harden, Reveal;
        /// <summary>Nao age; nao tropeca ao ser golpeado; passa por caido.</summary>
        public readonly bool Stun, Steady, Hide;
        /// <summary>Golpes que ainda aguenta; 0 = nao conta.</summary>
        public int Hits { get; internal set; }
        public float Left { get; internal set; }
        internal float Next;
        public Effect(string id, SkillRank r) { Id = id; Total = Left = r.seconds; Guard = r.guard; Weaken = r.weaken; Sunder = r.sunder; Rage = r.rage; Ward = r.ward; Hits = r.hits; Haste = r.haste; Aim = r.aim; Reveal = r.reveal; Steady = r.ward > 0f; }
        /// <summary>Atordoado, ou fingindo de caido (hide), por um tempo.</summary>
        public Effect(string id, float seconds, bool hide) { Id = id; Total = Left = seconds; Hide = hide; Stun = !hide; }
        public Effect(MobSkill s) { Id = s.id; Total = Left = s.seconds; Drain = s.poison; Every = Next = s.every; Haste = s.haste; Harden = s.harden; }
    }

    /// <summary>Habilidades aprendidas por um personagem.</summary>
    public class SkillBook
    {
        private readonly Dictionary<string, SkillDef> known; // as da classe
        private readonly Dictionary<string, int> ranks = new Dictionary<string, int>();

        public IReadOnlyList<SkillDef> All { get; }
        /// <summary>Pontos gastos nas habilidades de uma classe. As que vieram de favores nao contam.</summary>
        public int SpentOn(ClassDef c) => (c.skills ?? Array.Empty<string>()).Where(id => !known[id].Gift).Sum(RankOf);
        public IEnumerable<AttributeValue> Saved => ranks.Select(r => new AttributeValue { id = r.Key, value = r.Value });

        public SkillBook(IReadOnlyList<SkillDef> skills) { All = skills; known = skills.ToDictionary(s => s.id); }

        public int RankOf(string id) => id != null && ranks.TryGetValue(id, out int n) ? n : 0;
        /// <summary>Numeros do grau atual; nulo se ainda nao aprendeu.</summary>
        public SkillRank Current(SkillDef s) => RankOf(s.id) == 0 ? null : s.ranks[RankOf(s.id) - 1];

        public bool Knows(string id) => id != null && known.ContainsKey(id);

        public Refusal CanLearn(string id, int level, int points)
        {
            if (!Knows(id)) return Refusal.UnknownSkill;
            SkillDef s = known[id];
            if (RankOf(id) >= s.ranks.Length) return Refusal.SkillAtMax;
            if (s.Gift) return Refusal.NeedsFavor;
            if (level < s.level) return Refusal.LevelTooLow;
            if (!string.IsNullOrEmpty(s.needs) && RankOf(s.needs) < s.needsRank) return Refusal.NeedsSkill;
            return points > 0 ? Refusal.None : Refusal.NoSkillPoints;
        }

        internal void Learn(string id) => ranks[id] = RankOf(id) + 1;

        /// <summary>Outro livro igual, para experimentar sem mexer neste.</summary>
        internal SkillBook Copy() { var b = new SkillBook(All); foreach (KeyValuePair<string, int> r in ranks) b.ranks[r.Key] = r.Value; return b; }

        /// <summary>
        /// Refaz o aprendizado gravado, grau por grau e na ordem que as regras atuais aceitam.
        /// O que nao for mais possivel volta como ponto livre. can diz se o proximo grau pode ser aprendido.
        /// </summary>
        internal void Relearn(IEnumerable<AttributeValue> saved, Func<string, Refusal> can)
        {
            var wanted = (saved ?? Enumerable.Empty<AttributeValue>()).Where(v => v?.id != null && known.ContainsKey(v.id)).GroupBy(v => v.id).ToDictionary(g => g.Key, g => g.Max(v => v.value));
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (SkillDef s in All)
                    while (wanted.TryGetValue(s.id, out int goal) && RankOf(s.id) < goal && (s.Gift ? RankOf(s.id) < s.ranks.Length : can(s.id) == Refusal.None)) { Learn(s.id); moved = true; }
            }
        }
    }
}
