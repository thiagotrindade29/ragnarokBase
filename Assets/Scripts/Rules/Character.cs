using System;
using System.Collections.Generic;
using System.Linq;

namespace Solverde.Rules
{
    /// <summary>Ganho por nivel e curva de experiencia.</summary>
    [Serializable]
    public class Growth
    {
        public int maxLevel, maxHp, attack, defense, accuracy, evasion, maxEnergy, firstLevelExp;
        public float curve;
        public int ExpToNext(int level) => (int)Math.Round(firstLevelExp * Math.Pow(level, curve));
    }

    /// <summary>O que fica gravado do personagem (formato 3).</summary>
    [Serializable]
    public class CharacterSave
    {
        public string classId = "";
        public int level = 1, exp, gold, hp = -1;
        /// <summary>Nivel de classe e experiencia dele (formato 3).</summary>
        public int classLevel = 1, classExp;
        /// <summary>Energia ao gravar; -1 = cheia. Arquivos de antes das habilidades nao tem este campo nem o seguinte.</summary>
        public float energy = -1f;
        /// <summary>Grau de cada habilidade aprendida.</summary>
        public List<AttributeValue> skills = new List<AttributeValue>();
        /// <summary>Habilidade em cada atalho da barra. Arquivos de antes dos atalhos nao tem este campo.</summary>
        public List<string> bar = new List<string>();
        /// <summary>Grau de refino das pecas vestidas, por lugar. Os campos de cada lugar guardam a peca comum.</summary>
        public List<AttributeValue> grades = new List<AttributeValue>();
        /// <summary>Pontos postos em cada atributo.</summary>
        public List<AttributeValue> spent = new List<AttributeValue>();
        /// <summary>Pontos livres no momento da gravacao, para consulta: ao carregar sao recalculados pelo nivel.</summary>
        public int points;
        public string weapon = "", shield = "", head = "", armor = "", boots = "", charm = "";
        /// <summary>Flecha escolhida. Arquivos de antes do arco nao tem este campo.</summary>
        public string ammo = "";
        public List<Stack> items = new List<Stack>();
        /// <summary>Itens no bau e chefes ja vencidos. Arquivos de antes das Minas nao tem estes campos.</summary>
        public List<Stack> chest = new List<Stack>();
        public List<string> trophies = new List<string>();
        /// <summary>Numeros de combate no momento da gravacao, para consulta. Ao carregar valem os recalculados pelas tabelas atuais.</summary>
        public Stats attributes;
    }

    /// <summary>Classe, nivel, atributos, dinheiro, mochila e equipamento do jogador.</summary>
    public class Character : ICharacterView
    {
        public ClassDef Class { get; private set; }
        public IReadOnlyList<ClassDef> Lineage { get; private set; }
        public int ClassLevel { get; private set; } = 1;
        public int ClassExp { get; private set; }
        public int Level { get; private set; } = 1;
        public int Exp { get; private set; }
        public int Gold { get; private set; }
        public Bag Bag { get; }
        /// <summary>Bau: o mesmo em qualquer lugar que guarde itens.</summary>
        public Bag Chest { get; }
        public IReadOnlyList<Stack> Stored => Chest.Stacks;
        private readonly List<string> trophies = new List<string>();
        public bool Slew(string boss) => trophies.Contains(boss);
        internal void Triumph(string boss) { if (!Slew(boss)) trophies.Add(boss); }
        public IReadOnlyList<Stack> Items => Bag.Stacks;
        public int Count(string item) => Bag.Count(item);
        /// <summary>Muda sempre que nivel, atributo ou equipamento muda.</summary>
        public Stats Stats { get; private set; }
        public IReadOnlyList<AttributeScore> Attributes { get; private set; }

        public SkillBook Skills { get; private set; }
        public int SkillPoints => SkillPointsIn(Class);
        /// <summary>Uma classe deixada para tras vale como completa.</summary>
        private int LevelIn(ClassDef c) => c == Class ? ClassLevel : c.maxClassLevel;
        public int SkillPointsIn(ClassDef c) => c.SkillPointsAt(LevelIn(c)) - Skills.SpentOn(c);

        private readonly GameTables tables;
        private readonly Dictionary<string, int> spent = new Dictionary<string, int>();
        private readonly Dictionary<string, string> worn = new Dictionary<string, string>();

        public bool AtMaxLevel => Level >= Class.growth.maxLevel;
        public int ExpToNext => Class.growth.ExpToNext(Level);
        public bool AtMaxClassLevel => ClassLevel >= Class.maxClassLevel;
        public int ClassExpToNext => Class.ClassExpToNext(ClassLevel);
        public int Points => Class.PointsAt(Level) - spent.Values.Sum(tables.Points.TotalCost);

        /// <summary>Le o que foi gravado e descarta o que nao existe mais no jogo.</summary>
        public Character(GameTables tables, CharacterSave save)
        {
            this.tables = tables;
            Bag = new Bag(id => tables.Items[id].Stack);
            Chest = new Bag(id => tables.Items[id].Stack, Bag.ChestSlots);
            trophies.AddRange((save.trophies ?? new List<string>()).Where(t => t != null && tables.Bounties.ContainsKey(t)).Distinct());
            Class = tables.Classes.TryGetValue(save.classId ?? "", out ClassDef known) ? known : tables.Classes[tables.DefaultClass];
            Level = Math.Max(1, Math.Min(Class.growth.maxLevel, save.level));
            Exp = AtMaxLevel ? 0 : Math.Max(0, Math.Min(ExpToNext - 1, save.exp));
            Gold = Math.Max(0, save.gold);
            foreach (AttributeValue a in save.spent ?? new List<AttributeValue>())
                if (a?.id != null && a.value > 0 && a.value <= Class.PointsAt(Level) && Open(a.id)) spent[a.id] = a.value;
            if (Points < 0) spent.Clear(); // gastou mais do que o nivel permite: devolve tudo para distribuir de novo
            ClassLevel = Math.Max(1, Math.Min(Class.maxClassLevel, save.classLevel));
            ClassExp = AtMaxClassLevel ? 0 : Math.Max(0, Math.Min(ClassExpToNext - 1, save.classExp));
            Study(save.skills);
            Recall(save.bar);
            Fill(Bag, save.items);
            Fill(Chest, save.chest);
            foreach ((string kind, string plain) in new[] { (ItemKind.Weapon, save.weapon), (ItemKind.Shield, save.shield), (ItemKind.Head, save.head), (ItemKind.Armor, save.armor), (ItemKind.Boots, save.boots), (ItemKind.Charm, save.charm) })
            {
                string id = string.IsNullOrEmpty(plain) ? "" : Known(plain, (save.grades ?? new List<AttributeValue>()).Where(g => g?.id == kind).Select(g => g.value).FirstOrDefault());
                if (string.IsNullOrEmpty(id) || !tables.Items.TryGetValue(id, out Item i) || !i.Wearable) continue;
                // peca que a classe nao usa ou sem lugar vai para a mochila; so fica no corpo se nao couber
                bool clash = worn.ContainsKey(i.kind) || !Class.gear.Contains(i.type) || Displaced(worn, i).Any();
                if (clash && Bag.Add(id, 1)) continue;
                if (!worn.ContainsKey(i.kind)) worn[i.kind] = id;
            }
            quiver = save.ammo ?? "";
            Refresh();
            Bag.Changed += Restring;
        }

        public CharacterSave Save(int hp, float energy = -1f) => new CharacterSave
        {
            classId = Class.id, classLevel = ClassLevel, classExp = ClassExp, level = Level, exp = Exp, gold = Gold, hp = hp, energy = energy, attributes = Stats, points = Points, skills = Skills.Saved.ToList(), bar = bar.ToList(),
            spent = spent.Select(s => new AttributeValue { id = s.Key, value = s.Value }).ToList(),
            weapon = Id(ItemKind.Weapon), shield = Id(ItemKind.Shield), head = Id(ItemKind.Head), armor = Id(ItemKind.Armor), boots = Id(ItemKind.Boots), charm = Id(ItemKind.Charm), ammo = quiver,
            grades = worn.Where(w => Refining.Grade(w.Value) > 0).Select(w => new AttributeValue { id = w.Key, value = Refining.Grade(w.Value) }).ToList(),
            items = List(Bag), chest = List(Chest), trophies = trophies.ToList()
        };

        private static List<Stack> List(Bag bag) => bag.Stacks.Select(s => new Stack { item = Refining.Origin(s.item), count = s.count, grade = Refining.Grade(s.item) }).ToList();

        private void Fill(Bag bag, List<Stack> saved)
        {
            foreach (Stack s in saved ?? new List<Stack>())
            {
                string id = s?.item == null ? "" : Known(s.item, s.grade);
                if (tables.Items.ContainsKey(id)) bag.Add(id, Math.Min(s.count, tables.Items[id].Stack - bag.Count(id)));
            }
        }

        /// <summary>Passa itens da mochila para o bau, ou de volta. Tudo ou nada.</summary>
        internal Refusal Carry(string item, int count, bool store)
        {
            Bag from = store ? Bag : Chest, to = store ? Chest : Bag;
            if (count < 1 || from.Count(item) < count) return Refusal.NotOwned;
            if (!to.Add(item, count)) return store ? Refusal.ChestFull : Refusal.BagFull;
            from.Remove(item, count);
            return Refusal.None;
        }

        private string Id(string kind) => worn.TryGetValue(kind, out string id) ? Refining.Origin(id) : "";

        /// <summary>A peca no grau gravado ou, se ele nao existe mais, no maior grau que existe.</summary>
        private string Known(string plain, int grade)
        {
            for (grade = Math.Min(grade, tables.Refining.steps.Length); grade > 0; grade--) if (tables.Items.ContainsKey(Refining.Id(plain, grade))) return Refining.Id(plain, grade);
            return plain;
        }

        internal void Pay(long amount) => Gold = (int)Math.Max(0, Math.Min(int.MaxValue, Gold + amount));

        // ---------- arco e flechas
        private string quiver = "", strung; // escolhida pelo jogador; a que entrou na ultima conta
        public bool Archery => Worn(ItemKind.Weapon)?.Bow == true;
        public Item Arrow => Archery ? Nocked : null;
        private Item Nocked => Bag.Count(quiver) > 0 ? tables.Items[quiver] : Bag.Stacks.Select(s => tables.Items[s.item]).Where(i => i.kind == ItemKind.Ammo && i.level <= Level).OrderBy(i => i.attack).FirstOrDefault();
        /// <summary>A flecha em uso acabou, ou chegaram as primeiras: os numeros mudam.</summary>
        private void Restring() { if (Arrow?.id != strung) Refresh(); }

        internal Refusal Shoot(int arrows) => !Archery ? Refusal.NeedsBow : arrows < 1 || Arrow == null || !Bag.Remove(Arrow.id, arrows) ? Refusal.NoArrows : Refusal.None;

        public Refusal CanCraft(Recipe r) => r.needs.Any(n => Count(n.item) < n.count) ? Refusal.NoMaterial : Gold < r.gold ? Refusal.NotEnoughGold : Bag.Fits(r.item, r.count) ? Refusal.None : Refusal.BagFull;

        internal Refusal Craft(Recipe r)
        {
            Refusal no = CanCraft(r);
            if (no != Refusal.None) return no;
            Pay(-r.gold);
            foreach (Stack n in r.needs) Bag.Remove(n.item, n.count);
            Bag.Add(r.item, r.count);
            return Refusal.None;
        }

        public Item Worn(string kind) => kind == ItemKind.Ammo ? Arrow : worn.TryGetValue(kind, out string id) ? tables.Items[id] : null;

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

        // ---------- classe
        public int GainClassExp(int amount)
        {
            int before = ClassLevel;
            if (AtMaxClassLevel || amount <= 0) return 0;
            long total = (long)ClassExp + amount;
            while (!AtMaxClassLevel && total >= ClassExpToNext) { total -= ClassExpToNext; ClassLevel++; }
            ClassExp = AtMaxClassLevel ? 0 : (int)total;
            if (ClassLevel != before) Refresh();
            return ClassLevel - before;
        }

        /// <summary>So no ultimo nivel de classe e sem pontos de habilidade guardados.</summary>
        public Refusal CanPromote(ClassDef to) => to.from != Class.id ? Refusal.WrongClass : !AtMaxClassLevel ? Refusal.ClassLevelTooLow : SkillPoints > 0 ? Refusal.PointsLeft : Move(to, false) ? Refusal.None : Refusal.BagFull;

        /// <summary>
        /// Presentes da classe e pecas que ela nao usa: a arma nova vai para a mao e o que sai do corpo, para a mochila.
        /// Sem act so experimenta. Falso = nao cabe.
        /// </summary>
        private bool Move(ClassDef to, bool act)
        {
            var body = new Dictionary<string, string>(worn);
            var coming = new List<Stack>();
            void Off(string kind) { coming.Add(new Stack { item = body[kind], count = 1 }); body.Remove(kind); }
            foreach (string kind in body.Keys.Where(k => !to.gear.Contains(tables.Items[body[k]].type)).ToArray()) Off(kind);
            foreach (Stack g in to.gifts ?? Array.Empty<Stack>())
            {
                Item i = tables.Items[g.item];
                if (i.kind != ItemKind.Weapon) { coming.Add(g); continue; }
                foreach (string kind in Displaced(body, i)) Off(kind);
                body[i.kind] = i.id;
            }
            var trial = new Bag(id => tables.Items[id].Stack);
            foreach (Stack s in Bag.Stacks) trial.Add(s.item, s.count);
            if (!coming.All(s => trial.Add(s.item, s.count))) return false;
            if (!act) return true;
            worn.Clear();
            foreach (KeyValuePair<string, string> w in body) worn[w.Key] = w.Value;
            foreach (Stack s in coming) Bag.Add(s.item, s.count);
            return true;
        }

        /// <summary>Comeca a classe nova no nivel 1. Nivel, equipamento e o que ja sabia continuam; os pontos de atributo tambem, a nao ser que a classe os devolva (respec).</summary>
        internal Refusal Promote(ClassDef to)
        {
            Refusal no = CanPromote(to);
            if (no != Refusal.None) return no;
            List<AttributeValue> known = Skills.Saved.ToList();
            Move(to, true);
            if (to.respec) spent.Clear();
            Class = to;
            ClassLevel = 1;
            ClassExp = 0;
            Study(known);
            Refresh();
            return Refusal.None;
        }

        /// <summary>Monta o livro de habilidades da classe e das anteriores, com o que ja foi aprendido.</summary>
        private void Study(IEnumerable<AttributeValue> known)
        {
            var path = new List<ClassDef>();
            for (ClassDef c = Class; c != null && !path.Contains(c); c = string.IsNullOrEmpty(c.from) ? null : tables.Classes[c.from]) path.Add(c);
            Lineage = path;
            Skills = new SkillBook(path.SelectMany(c => c.skills ?? Array.Empty<string>()).Select(id => tables.Skills[id]).ToArray());
            Skills.Relearn(known, id => CanLearn(id));
        }

        // ---------- atributos
        private int Spent(string attribute) => spent.TryGetValue(attribute, out int n) ? n : 0;
        private bool Open(string attribute) => tables.Attributes.Any(a => a.id == attribute && !a.reserved);
        public int CostOf(string attribute) => tables.Points.Cost(Spent(attribute));

        public Refusal Raise(string attribute)
        {
            if (attribute == null || !Open(attribute)) return Refusal.UnknownAttribute;
            if (Points < CostOf(attribute)) return Refusal.NoPoints;
            spent[attribute] = Spent(attribute) + 1;
            Refresh();
            return Refusal.None;
        }

        // ---------- habilidades
        public Refusal CanLearn(params string[] skills)
        {
            if (skills == null) return Refusal.UnknownSkill;
            SkillBook trial = Skills.Copy();
            foreach (string id in skills)
            {
                ClassDef c = Lineage.FirstOrDefault(l => l.skills != null && l.skills.Contains(id));
                Refusal no = c == null ? Refusal.UnknownSkill : trial.CanLearn(id, LevelIn(c), c.SkillPointsAt(LevelIn(c)) - trial.SpentOn(c));
                if (no != Refusal.None) return no;
                trial.Learn(id);
            }
            return Refusal.None;
        }

        public Refusal CanDoFavor(SkillDef skill) => !Skills.Knows(skill.id) ? Refusal.WrongClass : Skills.RankOf(skill.id) > 0 ? Refusal.SkillAtMax : skill.favor.needs.Any(n => Count(n.item) < n.count) ? Refusal.NoMaterial : Refusal.None;

        internal Refusal DoFavor(SkillDef skill)
        {
            Refusal no = CanDoFavor(skill);
            if (no != Refusal.None) return no;
            foreach (Stack n in skill.favor.needs) Bag.Remove(n.item, n.count);
            Skills.Learn(skill.id);
            Refresh();
            return Refusal.None;
        }

        public Refusal Learn(params string[] skills)
        {
            Refusal no = CanLearn(skills);
            if (no != Refusal.None) return no;
            foreach (string id in skills)
            {
                Skills.Learn(id);
                // habilidade ativa nova entra no primeiro atalho livre
                int free = Array.IndexOf(bar, "");
                if (free >= 0 && Usable(id) && !bar.Contains(id)) bar[free] = id;
            }
            Refresh();
            return Refusal.None;
        }

        // ---------- barra de atalhos
        public const int BarSlots = 8;
        private readonly string[] bar = Enumerable.Repeat("", BarSlots).ToArray();
        public IReadOnlyList<string> Bar => bar;
        /// <summary>Ativa e ja aprendida: pode ocupar um atalho.</summary>
        private bool Usable(string id) => Skills.RankOf(id) > 0 && tables.Skills[id].Active;

        public Refusal Arrange(int slot, string skill)
        {
            if (slot < 0 || slot >= BarSlots) return Refusal.NotUsable;
            if (string.IsNullOrEmpty(skill)) { bar[slot] = ""; return Refusal.None; }
            if (!Skills.Knows(skill)) return Refusal.UnknownSkill;
            if (!Usable(skill)) return tables.Skills[skill].Active ? Refusal.SkillNotLearned : Refusal.NotUsable;
            int old = Array.IndexOf(bar, skill);
            if (old >= 0) bar[old] = bar[slot];
            bar[slot] = skill;
            return Refusal.None;
        }

        /// <summary>Refaz a barra gravada. Sem ela (arquivo antigo), cada habilidade fica na tecla que ja tinha: a da ordem da classe.</summary>
        private void Recall(List<string> saved)
        {
            string[] from = saved != null && saved.Count > 0 ? saved.ToArray() : Skills.All.Where(s => s.Active).Select(s => s.id).ToArray();
            for (int i = 0; i < Math.Min(BarSlots, from.Length); i++) if (Usable(from[i]) && !bar.Contains(from[i])) bar[i] = from[i];
        }

        /// <summary>None = pode usar com o que aprendeu e veste. Energia e recarga sao do combate.</summary>
        public Refusal CanUse(SkillDef skill) => !skill.Active ? Refusal.NotUsable : Skills.RankOf(skill.id) == 0 ? Refusal.SkillNotLearned : !string.IsNullOrEmpty(skill.wears) && Worn(skill.wears) == null ? Refusal.NeedsShield :
            !string.IsNullOrEmpty(skill.weapon) && Worn(ItemKind.Weapon)?.type != skill.weapon ? Refusal.NeedsBow : Skills.Current(skill).arrows > (Arrow == null ? 0 : Count(Arrow.id)) ? Refusal.NoArrows : skill.makes != null && skill.makes.Any ? CanCraft(skill.makes) : Refusal.None;

        // ---------- equipamento
        public Refusal CanWear(Item item) => !item.Wearable && item.kind != ItemKind.Ammo ? Refusal.NotUsable : !Class.gear.Contains(item.type) ? Refusal.WrongClass : Level < item.level ? Refusal.LevelTooLow : Refusal.None;

        /// <summary>Pecas que precisam sair para esta entrar: a do mesmo lugar e, com armas de duas maos, o escudo.</summary>
        private List<string> Displaced(Dictionary<string, string> body, Item item) => body.Where(w =>
            w.Key == item.kind || item.kind == ItemKind.Weapon && item.hands == 2 && w.Key == ItemKind.Shield ||
            item.kind == ItemKind.Shield && w.Key == ItemKind.Weapon && tables.Items[w.Value].hands == 2).Select(w => w.Key).ToList();

        /// <summary>Veste um item da mochila; o que ele substitui volta para ela. Tudo ou nada.</summary>
        public Refusal Wear(Item item)
        {
            Refusal no = CanWear(item);
            if (no != Refusal.None) return no;
            if (item.kind == ItemKind.Ammo) { if (Count(item.id) == 0) return Refusal.NotOwned; quiver = item.id; Refresh(); return Refusal.None; } // continua na mochila
            if (!Bag.Remove(item.id, 1)) return Refusal.NotOwned;
            List<string> leaving = Displaced(worn, item);
            for (int i = 0; i < leaving.Count; i++)
            {
                if (Bag.Add(worn[leaving[i]], 1)) continue;
                while (--i >= 0) Bag.Remove(worn[leaving[i]], 1); // nao coube: desfaz
                Bag.Add(item.id, 1);
                return Refusal.BagFull;
            }
            foreach (string kind in leaving) worn.Remove(kind);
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

        // ---------- refino
        public Refusal CanRefine(Item piece, bool wearing)
        {
            RefineStep step = tables.Refining.Next(piece);
            if (step == null) return piece.Grade > 0 ? Refusal.RefineAtMax : Refusal.NotRefinable;
            if (!Has(piece, wearing)) return Refusal.NotOwned;
            if (step.needs.Any(n => Count(n.item) < n.count)) return Refusal.NoMaterial;
            if (Gold < step.gold) return Refusal.NotEnoughGold;
            // a peca melhorada precisa de lugar proprio quando sobra outra igual a antiga
            string next = Refining.Id(piece.Origin, piece.Grade + 1);
            return wearing || Count(piece.id) == 1 && Count(next) == 0 || Bag.Fits(next, 1) ? Refusal.None : Refusal.BagFull;
        }

        /// <summary>Paga e tenta. Se falhar, a peca continua no mesmo grau.</summary>
        internal RefineResult Refine(Item piece, bool wearing, IDice dice)
        {
            var result = new RefineResult { refusal = CanRefine(piece, wearing), item = piece.id };
            if (result.refusal != Refusal.None) return result;
            RefineStep step = tables.Refining.Next(piece);
            Pay(-step.gold);
            foreach (Stack n in step.needs) Bag.Remove(n.item, n.count);
            if (!(result.success = dice.Roll() < step.chance)) return result;
            Become(piece, wearing, result.item = Refining.Id(piece.Origin, piece.Grade + 1));
            Refresh();
            return result;
        }

        /// <summary>Troca uma peca, no corpo ou na mochila, por outra versao dela. Falso = nao coube e nada mudou.</summary>
        private bool Become(Item piece, bool wearing, string id)
        {
            if (wearing) { worn[piece.kind] = id; return true; }
            Bag.Remove(piece.id, 1);
            if (Bag.Add(id, 1)) return true;
            Bag.Add(piece.id, 1);
            return false;
        }

        public Refusal CanInherit(Item from, bool fromWorn, Item to, bool toWorn)
        {
            if (from.kind != to.kind || from.Origin == to.Origin || to.refine == null || !to.refine.Any || from.Grade <= to.Grade) return Refusal.NotRefinable;
            if (fromWorn && toWorn || !Has(from, fromWorn) || !Has(to, toWorn)) return Refusal.NotOwned;
            return Gold < tables.Refining.InheritCost(to) ? Refusal.NotEnoughGold : Refusal.None;
        }

        private bool Has(Item piece, bool wearing) => wearing ? Worn(piece.kind) == piece : Count(piece.id) > 0;

        /// <summary>A peca "to" recebe o grau de "from", que volta a ser comum. Tudo ou nada.</summary>
        internal Refusal Inherit(Item from, bool fromWorn, Item to, bool toWorn)
        {
            Refusal no = CanInherit(from, fromWorn, to, toWorn);
            if (no != Refusal.None) return no;
            if (!Become(from, fromWorn, from.Origin)) return Refusal.BagFull;
            if (!Become(to, toWorn, Refining.Id(to.Origin, from.Grade))) { Become(tables.Items[from.Origin], fromWorn, from.id); return Refusal.BagFull; }
            Pay(-tables.Refining.InheritCost(to));
            Refresh();
            return Refusal.None;
        }

        // ---------- numeros de combate
        public Stats Preview(Item item)
        {
            var body = new Dictionary<string, string>(worn);
            foreach (string kind in Displaced(body, item)) body.Remove(kind);
            body[item.kind] = item.id;
            return Compute(Scores(body), body);
        }

        public Stats PreviewRaise(string attribute)
        {
            List<AttributeScore> scores = Scores(worn);
            foreach (AttributeScore s in scores) if (s.Def.id == attribute) s.Spent++;
            return Compute(scores, worn);
        }

        private void Refresh() { List<AttributeScore> scores = Scores(worn); Attributes = scores; Stats = Compute(scores, worn); strung = Arrow?.id; }

        private List<AttributeScore> Scores(Dictionary<string, string> body) => tables.Attributes.Where(a => !a.reserved).Select(a => new AttributeScore
        {
            Def = a, Spent = Spent(a.id), Gear = body.Values.Sum(id => tables.Items[id].Bonus(a.id)),
            Base = Class.attributes.Where(v => v.id == a.id).Sum(v => v.value),
            Skill = Skills.All.Where(s => !s.Active).Select(Skills.Current).Where(r => r?.attributes != null).Sum(r => r.attributes.Where(v => v.id == a.id).Sum(v => v.value)),
            Mastery = (Class.mastery ?? Array.Empty<AttributeValue>()).Count(m => m.id == a.id && m.value <= ClassLevel)
        }).ToList();

        /// <summary>Classe no nivel atual + pontos acima do valor inicial + numeros diretos das pecas. Cada parcela entra uma unica vez.</summary>
        private Stats Compute(List<AttributeScore> scores, Dictionary<string, string> body)
        {
            int up = Level - 1;
            Stats b = Class.stats;
            Growth g = Class.growth;
            Item held = body.TryGetValue(ItemKind.Weapon, out string id) ? tables.Items[id] : null;
            SkillRank[] passive = Skills.All.Where(s => !s.Active && (string.IsNullOrEmpty(s.weapon) || s.weapon == held?.type)).Select(Skills.Current).Where(r => r != null).ToArray();
            bool bow = held?.Bow == true;
            Item[] gear = body.Values.Select(i => tables.Items[i]).Append(bow ? Nocked : null).Where(i => i != null).ToArray();
            float Points(Func<AttributeDef, float> of) => scores.Sum(s => of(s.Def) * s.Extra);
            int Whole(Func<AttributeDef, float> of) => (int)Math.Floor(Points(of) + 0.001f);
            int life = b.maxHp + g.maxHp * up + Whole(a => a.maxHp) + gear.Sum(i => i.maxHp);
            return new Stats
            {
                maxHp = life,
                attack = b.attack + g.attack * up + Whole(a => bow ? a.shot : a.attack) + gear.Sum(i => i.attack) + passive.Sum(r => r.attack),
                defense = b.defense + g.defense * up + Whole(a => a.defense) + gear.Sum(i => i.defense),
                accuracy = b.accuracy + g.accuracy * up + Whole(a => a.accuracy) + passive.Sum(r => r.accuracy),
                evasion = b.evasion + g.evasion * up + Whole(a => a.evasion) + gear.Sum(i => i.evasion),
                critical = b.critical + Points(a => a.critical) + gear.Sum(i => i.critical),
                interval = Math.Max(CombatRules.FastestStrike, b.interval / (1f + Points(a => a.haste))),
                range = bow ? held.range + passive.Sum(r => r.range) : b.range, regen = b.regen + passive.Sum(r => r.regen),
                maxEnergy = b.maxEnergy + g.maxEnergy * up, energyRegen = b.energyRegen + passive.Sum(r => r.energyRegen),
                pulse = passive.Sum(r => r.pulse) + (int)Math.Round(life * passive.Sum(r => r.pulsePart)), stride = passive.Sum(r => r.stride), rest = passive.Sum(r => r.rest),
                element = (bow ? Nocked?.element : null) ?? held?.element ?? ""
            };
        }
    }
}
