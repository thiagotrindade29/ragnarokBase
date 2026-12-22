using System;
using System.Collections.Generic;
using System.Linq;

namespace Solverde.Rules
{
    /// <summary>Ganho por nivel e curva de experiencia.</summary>
    [Serializable]
    public class Growth
    {
        public int maxLevel, maxHp, attack, defense, accuracy, evasion, firstLevelExp;
        public float curve;
        public int ExpToNext(int level) => (int)Math.Round(firstLevelExp * Math.Pow(level, curve));
    }

    /// <summary>O que fica gravado do personagem.</summary>
    [Serializable]
    public class CharacterSave
    {
        public int level = 1, exp, gold, hp = -1;
        public string weapon = "", armor = "", charm = "";
        public List<Stack> items = new List<Stack>();
        /// <summary>Atributos no momento da gravacao, para consulta. Ao carregar valem os recalculados pelas tabelas atuais.</summary>
        public Stats attributes;
    }

    /// <summary>Nivel, dinheiro, mochila e equipamento do jogador.</summary>
    public class Character : ICharacterView
    {
        public int Level { get; private set; } = 1;
        public int Exp { get; private set; }
        public int Gold { get; private set; }
        public Bag Bag { get; } = new Bag();
        public IReadOnlyList<Stack> Items => Bag.Stacks;
        public int Count(string item) => Bag.Count(item);
        /// <summary>Muda sempre que nivel ou equipamento muda.</summary>
        public Stats Stats { get; private set; }

        private readonly Stats basis;
        private readonly Growth growth;
        private readonly IReadOnlyDictionary<string, Item> items;
        private readonly Dictionary<string, string> worn = new Dictionary<string, string>();

        public bool AtMaxLevel => Level >= growth.maxLevel;
        public int ExpToNext => growth.ExpToNext(Level);

        /// <summary>Le o que foi gravado e descarta o que nao existe mais no jogo.</summary>
        public Character(Stats basis, Growth growth, IReadOnlyDictionary<string, Item> items, CharacterSave save)
        {
            this.basis = basis; this.growth = growth; this.items = items;
            Level = Math.Max(1, Math.Min(growth.maxLevel, save.level));
            Exp = AtMaxLevel ? 0 : Math.Max(0, Math.Min(ExpToNext - 1, save.exp));
            Gold = Math.Max(0, save.gold);
            foreach (Stack s in save.items ?? new List<Stack>())
                if (s?.item != null && items.ContainsKey(s.item)) Bag.Add(s.item, Math.Min(s.count, Bag.MaxStack - Bag.Count(s.item)));
            foreach (string id in new[] { save.weapon, save.armor, save.charm })
                if (!string.IsNullOrEmpty(id) && items.TryGetValue(id, out Item i) && i.Wearable) worn[i.kind] = id;
            Refresh();
        }

        public CharacterSave Save(int hp) => new CharacterSave
        {
            level = Level, exp = Exp, gold = Gold, hp = hp, attributes = Stats,
            weapon = Worn(ItemKind.Weapon)?.id ?? "", armor = Worn(ItemKind.Armor)?.id ?? "", charm = Worn(ItemKind.Charm)?.id ?? "",
            items = Bag.Stacks.Select(s => new Stack { item = s.item, count = s.count }).ToList()
        };

        internal void Pay(long amount) => Gold = (int)Math.Max(0, Math.Min(int.MaxValue, Gold + amount));

        public Item Worn(string kind) => worn.TryGetValue(kind, out string id) ? items[id] : null;

        /// <summary>Soma experiencia e devolve quantos niveis subiu.</summary>
        public int GainExp(int amount)
        {
            int before = Level;
            if (AtMaxLevel || amount <= 0) return 0;
            long total = (long)Exp + amount;
            while (!AtMaxLevel && total >= ExpToNext) { total -= ExpToNext; Level++; }
            Exp = AtMaxLevel ? 0 : (int)total;
            if (Level != before) Refresh();
            return Level - before;
        }

        /// <summary>Veste um item da mochila; o que estava no lugar volta para ela.</summary>
        public Refusal Wear(Item item)
        {
            if (!item.Wearable) return Refusal.NotUsable;
            Item old = Worn(item.kind);
            if (Level < item.level) return Refusal.LevelTooLow;
            if (!Bag.Remove(item.id, 1)) return Refusal.NotOwned;
            if (old != null && !Bag.Add(old.id, 1)) { Bag.Add(item.id, 1); return Refusal.BagFull; }
            worn[item.kind] = item.id;
            Refresh();
            return Refusal.None;
        }

        public Refusal TakeOff(string kind)
        {
            Item old = Worn(kind);
            if (old == null) return Refusal.NotOwned;
            if (!Bag.Add(old.id, 1)) return Refusal.BagFull;
            worn.Remove(kind);
            Refresh();
            return Refusal.None;
        }

        private void Refresh()
        {
            int up = Level - 1;
            Item[] gear = worn.Values.Select(id => items[id]).ToArray();
            Stats = new Stats
            {
                maxHp = basis.maxHp + growth.maxHp * up + gear.Sum(g => g.maxHp),
                attack = basis.attack + growth.attack * up + gear.Sum(g => g.attack),
                defense = basis.defense + growth.defense * up + gear.Sum(g => g.defense),
                accuracy = basis.accuracy + growth.accuracy * up,
                evasion = basis.evasion + growth.evasion * up + gear.Sum(g => g.evasion),
                critical = basis.critical + gear.Sum(g => g.critical),
                interval = basis.interval, range = basis.range, regen = basis.regen
            };
        }
    }
}
