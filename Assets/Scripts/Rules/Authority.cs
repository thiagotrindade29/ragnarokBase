using System;
using System.Collections.Generic;
using System.Linq;

namespace Solverde.Rules
{
    /// <summary>Por que um pedido foi recusado. None = aceito.</summary>
    public enum Refusal { None, UnknownItem, NotOwned, BagFull, LevelTooLow, NotUsable, NotNeeded, NotEnoughGold, ShopRefuses, UnknownDrop, WrongClass, NoPoints, UnknownAttribute,
        UnknownSkill, SkillAtMax, NeedsSkill, NoSkillPoints, SkillNotLearned, NeedsShield, SkillResting, NoEnergy,
        NotRefinable, RefineAtMax, NoMaterial, NeedsFavor, ClassLevelTooLow, PointsLeft,
        NeedsBow, NoArrows, UnknownRecipe, ChestFull }

    [Serializable]
    public class Drop { public int id; public string item; }

    /// <summary>Resultado de uma vitoria: experiencia, niveis (do personagem e da classe) e os itens que cairam.</summary>
    [Serializable]
    public class Reward { public int exp, levels, classLevels; public List<Drop> drops = new List<Drop>(); }

    /// <summary>
    /// Contrato do progresso. A tela so faz pedidos e le o estado: nunca altera nivel, dinheiro ou mochila.
    /// Hoje quem responde e o LocalAuthority; num jogo em rede, um cliente que envia estes mesmos pedidos ao servidor.
    /// Entradas e saidas sao ids e numeros, prontos para serializar.
    /// </summary>
    public interface IProgressAuthority
    {
        ICharacterView State { get; }
        Reward Defeat(string monsterId);
        Refusal PickUp(int dropId);
        void Expire(int dropId);
        /// <summary>Consome uma pocao. healing = quanto ela pode curar; quem aplica e o combate.</summary>
        Refusal Consume(string item, out int healing);
        Refusal Wear(string item);
        Refusal TakeOff(string kind);
        /// <summary>Gasta pontos para subir um atributo em 1.</summary>
        Refusal Raise(string attribute);
        /// <summary>Gasta um ponto por habilidade da lista, na ordem, para aprender ou subir um grau. Tudo ou nada.</summary>
        Refusal Learn(params string[] skills);
        /// <summary>Poe uma habilidade aprendida num atalho da barra; vazio = tira a que esta la. A que ja estava em outro atalho troca de lugar.</summary>
        Refusal Arrange(int slot, string skill);
        /// <summary>Troca de classe com o instrutor dela, no ultimo nivel da classe atual.</summary>
        Refusal Promote(string npc, string classId);
        /// <summary>Entrega o que um favor pede e aprende a habilidade.</summary>
        Refusal DoFavor(string npc, string skill);
        Refusal Discard(string item, int count);
        /// <summary>Agrupa a mochila por tipo de item.</summary>
        void SortBag();
        Refusal Buy(string npc, string item, int count);
        Refusal Sell(string npc, string item, int count);
        /// <summary>Guarda itens no bau com quem oferece um, ou os traz de volta.</summary>
        Refusal Store(string npc, string item, int count);
        Refusal Retrieve(string npc, string item, int count);
        /// <summary>Solta flechas da aljava. So com um arco na mao.</summary>
        Refusal Shoot(int arrows);
        /// <summary>Fabrica um lote com quem sabe fazer, ou com uma habilidade manual.</summary>
        Refusal Craft(string npc, string recipe);
        Refusal Carve(string skill);
        /// <summary>Tenta subir um grau de uma peca vestida ou da mochila.</summary>
        RefineResult Refine(string npc, string item, bool wearing);
        /// <summary>Passa o grau de uma peca para outra do mesmo lugar do corpo.</summary>
        Refusal Inherit(string npc, string from, bool fromWorn, string to, bool toWorn);
    }

    /// <summary>Leitura do personagem, sem nenhum jeito de altera-lo.</summary>
    public interface ICharacterView
    {
        int Level { get; }
        int Exp { get; }
        int ExpToNext { get; }
        bool AtMaxLevel { get; }
        int Gold { get; }
        Stats Stats { get; }
        IReadOnlyList<Stack> Items { get; }
        int Count(string item);
        /// <summary>O que esta no bau.</summary>
        IReadOnlyList<Stack> Stored { get; }
        /// <summary>Ja venceu este chefe.</summary>
        bool Slew(string boss);
        Item Worn(string kind);
        ClassDef Class { get; }
        /// <summary>Classe atual e as anteriores, da mais nova para a mais antiga.</summary>
        IReadOnlyList<ClassDef> Lineage { get; }
        int ClassLevel { get; }
        int ClassExp { get; }
        int ClassExpToNext { get; }
        bool AtMaxClassLevel { get; }
        /// <summary>Pontos de atributo ainda nao distribuidos.</summary>
        int Points { get; }
        IReadOnlyList<AttributeScore> Attributes { get; }
        /// <summary>Quantos pontos custa o proximo +1.</summary>
        int CostOf(string attribute);
        /// <summary>None = pode vestir agora (sem olhar se o item esta na mochila).</summary>
        Refusal CanWear(Item item);
        /// <summary>Como os numeros ficariam com o item vestido, ou com mais um ponto no atributo.</summary>
        Stats Preview(Item item);
        Stats PreviewRaise(string attribute);
        SkillBook Skills { get; }
        /// <summary>Pontos de habilidade livres da classe atual, e os de qualquer classe do caminho.</summary>
        int SkillPoints { get; }
        int SkillPointsIn(ClassDef c);
        /// <summary>None = pode gastar pontos nestes graus, nesta ordem.</summary>
        Refusal CanLearn(params string[] skills);
        /// <summary>Habilidade em cada atalho da barra; vazio = livre.</summary>
        IReadOnlyList<string> Bar { get; }
        Refusal CanPromote(ClassDef to);
        /// <summary>None = tem tudo o que o favor pede.</summary>
        Refusal CanDoFavor(SkillDef skill);
        Refusal CanUse(SkillDef skill);
        /// <summary>Flecha que o arco vai usar: a escolhida ou, se ela acabou, a mais simples que houver. Nulo sem arco ou sem flechas.</summary>
        Item Arrow { get; }
        /// <summary>Tem um arco na mao.</summary>
        bool Archery { get; }
        /// <summary>None = tem os materiais, as moedas e o espaco.</summary>
        Refusal CanCraft(Recipe recipe);
        /// <summary>None = tem a peca, o material e as moedas para tentar agora.</summary>
        Refusal CanRefine(Item piece, bool wearing);
        Refusal CanInherit(Item from, bool fromWorn, Item to, bool toWorn);
    }

    /// <summary>Tabelas do jogo, vindas dos arquivos de dados.</summary>
    public class GameTables
    {
        public IReadOnlyDictionary<string, ClassDef> Classes;
        public string DefaultClass;
        public AttributeDef[] Attributes;
        public PointRules Points;
        public IReadOnlyDictionary<string, SkillDef> Skills;
        /// <summary>Inclui uma versao por grau de refino.</summary>
        public IReadOnlyDictionary<string, Item> Items;
        public Refining Refining;
        public Crafting Crafting;
        public IReadOnlyDictionary<string, Shop> Shops;
        public IReadOnlyDictionary<string, Bounty> Bounties;
    }

    /// <summary>O que um monstro rende.</summary>
    [Serializable]
    public class Bounty { public int exp;
        /// <summary>Experiencia de classe, quando difere da outra; 0 = igual.</summary>
        public int classExp;
        public bool boss; public Loot[] loot; }

    /// <summary>Autoridade local: valida cada pedido com as mesmas regras que um servidor usaria.</summary>
    public class LocalAuthority : IProgressAuthority
    {
        private readonly GameTables tables;
        private readonly Character who;
        private readonly Func<IDice> dice;
        private readonly Dictionary<int, string> ground = new Dictionary<int, string>();
        private int nextDrop = 1;

        public ICharacterView State => who;

        public LocalAuthority(GameTables tables, CharacterSave save, Func<IDice> dice) { this.tables = tables; this.dice = dice; who = new Character(tables, save); }

        public CharacterSave Snapshot(int hp, float energy = -1f) => who.Save(hp, energy);

        public Reward Defeat(string monsterId)
        {
            Bounty b = tables.Bounties[monsterId];
            var reward = new Reward { exp = who.AtMaxLevel ? 0 : b.exp, levels = who.GainExp(b.exp), classLevels = who.GainClassExp(b.classExp > 0 ? b.classExp : b.exp) };
            if (b.boss) who.Triumph(monsterId);
            foreach (string item in Loot.Roll(b.loot, dice())) { ground[nextDrop] = item; reward.drops.Add(new Drop { id = nextDrop++, item = item }); }
            return reward;
        }

        public Refusal PickUp(int dropId)
        {
            if (!ground.TryGetValue(dropId, out string item)) return Refusal.UnknownDrop;
            if (!who.Bag.Add(item, 1)) return Refusal.BagFull;
            ground.Remove(dropId);
            return Refusal.None;
        }

        public void Expire(int dropId) => ground.Remove(dropId);

        public Refusal Consume(string id, out int healing)
        {
            healing = 0;
            if (!tables.Items.TryGetValue(id, out Item item)) return Refusal.UnknownItem;
            if (item.kind != ItemKind.Potion) return Refusal.NotUsable;
            if (!who.Bag.Remove(id, 1)) return Refusal.NotOwned;
            healing = item.heal;
            return Refusal.None;
        }

        public Refusal Wear(string id) => tables.Items.TryGetValue(id, out Item item) ? who.Wear(item) : Refusal.UnknownItem;
        public Refusal TakeOff(string kind) => who.TakeOff(kind);
        public Refusal Raise(string attribute) => who.Raise(attribute);
        public Refusal Learn(params string[] skills) => who.Learn(skills);
        public Refusal Arrange(int slot, string skill) => who.Arrange(slot, skill);
        public Refusal Promote(string npc, string id) => !tables.Classes.TryGetValue(id ?? "", out ClassDef to) ? Refusal.WrongClass : npc != to.trainer ? Refusal.ShopRefuses : who.Promote(to);
        public Refusal Shoot(int arrows) => who.Shoot(arrows);
        public Refusal Store(string npc, string item, int count) => Keeps(npc) ? who.Carry(item, count, true) : Refusal.ShopRefuses;
        public Refusal Retrieve(string npc, string item, int count) => Keeps(npc) ? who.Carry(item, count, false) : Refusal.ShopRefuses;
        private bool Keeps(string npc) => tables.Shops.TryGetValue(npc ?? "", out Shop s) && s.storage;
        public Refusal Craft(string npc, string id) => npc != tables.Crafting.npc ? Refusal.ShopRefuses : tables.Crafting.recipes.FirstOrDefault(r => r.id == id) is Recipe recipe ? who.Craft(recipe) : Refusal.UnknownRecipe;
        public Refusal Carve(string id) => !tables.Skills.TryGetValue(id ?? "", out SkillDef s) || !s.makes.Any ? Refusal.UnknownSkill : who.CanUse(s) is Refusal no && no != Refusal.None ? no : who.Craft(s.makes);
        public Refusal DoFavor(string npc, string id) => !tables.Skills.TryGetValue(id ?? "", out SkillDef s) || !s.Gift ? Refusal.UnknownSkill : npc != s.favor.npc ? Refusal.ShopRefuses : who.DoFavor(s);

        public Refusal Discard(string id, int count) => !tables.Items.ContainsKey(id) ? Refusal.UnknownItem : who.Bag.Remove(id, count) ? Refusal.None : Refusal.NotOwned;

        public void SortBag()
        {
            string[] kinds = new[] { ItemKind.Potion }.Concat(ItemKind.Worn).Append(ItemKind.Ammo).Append(ItemKind.Material).ToArray();
            List<string> ids = tables.Items.Keys.ToList();
            who.Bag.Sort(id => Array.IndexOf(kinds, tables.Items[id].kind) * 1000 + ids.IndexOf(id));
        }

        public Refusal Buy(string npc, string id, int count) => !tables.Items.TryGetValue(id, out Item item) ? Refusal.UnknownItem : tables.Shops.TryGetValue(npc, out Shop s) ? s.Buy(who, item, count) : Refusal.ShopRefuses;
        public Refusal Sell(string npc, string id, int count) => !tables.Items.TryGetValue(id, out Item item) ? Refusal.UnknownItem : tables.Shops.TryGetValue(npc, out Shop s) ? s.Sell(who, item, count) : Refusal.ShopRefuses;
        public RefineResult Refine(string npc, string id, bool wearing) => npc != tables.Refining.npc ? new RefineResult { refusal = Refusal.ShopRefuses, item = id } : !tables.Items.TryGetValue(id ?? "", out Item item) ? new RefineResult { refusal = Refusal.UnknownItem, item = id } : who.Refine(item, wearing, dice());
        public Refusal Inherit(string npc, string from, bool fromWorn, string to, bool toWorn) => npc != tables.Refining.npc ? Refusal.ShopRefuses : !tables.Items.TryGetValue(from ?? "", out Item a) || !tables.Items.TryGetValue(to ?? "", out Item b) ? Refusal.UnknownItem : who.Inherit(a, fromWorn, b, toWorn);
    }
}
