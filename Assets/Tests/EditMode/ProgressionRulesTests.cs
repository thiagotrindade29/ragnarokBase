using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;

/// <summary>Progressao, drops, mochila, equipamento, comercio e gravacao, sem cena.</summary>
public class ProgressionRulesTests
{
    private class Always : IDice { private readonly float v; public Always(float value) => v = value; public float Roll() => v; }

    private GameTables tables;
    private ClassDef Warrior => tables.Classes["guerreiro"];
    private string folder;

    [SetUp]
    public void Prepare() { tables = GameData.Load().Tables; folder = Path.Combine(Application.temporaryCachePath, "regras_" + System.Guid.NewGuid().ToString("N")); }

    [TearDown]
    public void Clean() { if (Directory.Exists(folder)) Directory.Delete(folder, true); }

    private LocalAuthority New(int gold = 0, int level = 1, float dice = 0f, params string[] items) => new LocalAuthority(tables, new CharacterSave { gold = gold, level = level, weapon = "espada_treino", items = items.Select(i => new Stack { item = i, count = 1 }).ToList() }, () => new Always(dice));

    // ---------- progressao
    [Test]
    public void ExperienciaAcumulaESobeVariosNiveis()
    {
        var c = new Character(tables, new CharacterSave());
        int need = c.ExpToNext;
        Assert.AreEqual(0, c.GainExp(need - 1));
        Assert.AreEqual(1, c.GainExp(1));
        Assert.AreEqual(2, c.Level);
        Assert.AreEqual(0, c.Exp);
        Assert.AreEqual(2, c.GainExp(Warrior.growth.ExpToNext(2) + Warrior.growth.ExpToNext(3) + 5));
        Assert.AreEqual(4, c.Level);
        Assert.AreEqual(5, c.Exp);
        Assert.AreEqual(0, c.GainExp(-50));
        Assert.AreEqual(5, c.Exp);
    }

    [Test]
    public void AtributosCrescemEOParamNoNivelMaximo()
    {
        var c = new Character(tables, new CharacterSave());
        Stats one = c.Stats;
        Assert.AreEqual(Warrior.stats.maxHp, one.maxHp);
        c.GainExp(int.MaxValue / 2);
        Assert.IsTrue(c.AtMaxLevel);
        Assert.AreEqual(Warrior.growth.maxLevel, c.Level);
        Assert.AreEqual(one.maxHp + Warrior.growth.maxHp * (c.Level - 1), c.Stats.maxHp);
        Assert.AreEqual(one.attack + Warrior.growth.attack * (c.Level - 1), c.Stats.attack);
        Assert.AreEqual(0, c.GainExp(9999));
        Assert.AreEqual(0, c.Exp);
    }

    [Test]
    public void CurvaDeExperienciaSempreCresce() { for (int l = 1; l < Warrior.growth.maxLevel; l++) Assert.Greater(Warrior.growth.ExpToNext(l + 1), Warrior.growth.ExpToNext(l)); }

    [Test]
    public void SubirDeNivelNaoRessuscitaENaoPassaDoMaximo()
    {
        var f = new Fighter(Warrior.stats, 50);
        f.Retune(new Stats { maxHp = 200 });
        Assert.AreEqual(50, f.Hp);
        f.Retune(new Stats { maxHp = 30 });
        Assert.AreEqual(30, f.Hp);
    }

    // ---------- classes e atributos
    [Test]
    public void ClasseEstaCompletaNosDados()
    {
        Assert.AreEqual("guerreiro", tables.DefaultClass);
        Assert.IsNotEmpty(Warrior.name);
        CollectionAssert.AreEquivalent(tables.Attributes.Select(a => a.id), Warrior.attributes.Select(a => a.id));
        foreach (Item i in tables.Items.Values.Where(i => i.Wearable)) CollectionAssert.Contains(Warrior.gear, i.type, i.id);
        foreach (Item i in tables.Items.Values.Where(i => i.attributes != null)) foreach (AttributeValue a in i.attributes) Assert.IsTrue(tables.Attributes.Any(d => d.id == a.id && !d.reserved), i.id);
    }

    [Test]
    public void ValorInicialNaoContaDuasVezes()
    {
        Stats s = New().State.Stats;
        Assert.AreEqual(Warrior.stats.maxHp, s.maxHp);
        Assert.AreEqual(Warrior.stats.attack, s.attack);
        Assert.AreEqual(Warrior.stats.defense, s.defense);
        Assert.AreEqual(Warrior.stats.interval, s.interval);
    }

    [TestCase("forca")] [TestCase("agilidade")] [TestCase("vigor")] [TestCase("precisao")] [TestCase("sorte")]
    public void CadaAtributoMudaOCombate(string id)
    {
        LocalAuthority a = New(level: 5);
        AttributeDef d = tables.Attributes.First(q => q.id == id);
        Stats before = a.State.Stats, promised = a.State.PreviewRaise(id);
        Assert.AreEqual(12, a.State.Points);
        Assert.AreEqual(Refusal.None, a.Raise(id));
        Assert.AreEqual(Refusal.None, a.Raise(id));
        Assert.AreEqual(10, a.State.Points);
        Stats now = a.State.Stats;
        Assert.AreEqual(before.attack + (int)(2 * d.attack), now.attack);
        Assert.AreEqual(before.maxHp + (int)(2 * d.maxHp), now.maxHp);
        Assert.AreEqual(before.defense + (int)(2 * d.defense), now.defense);
        Assert.AreEqual(before.accuracy + (int)(2 * d.accuracy), now.accuracy);
        Assert.AreEqual(before.evasion + (int)(2 * d.evasion), now.evasion);
        Assert.AreEqual(before.critical + 2 * d.critical, now.critical, 1e-4f);
        Assert.AreEqual(before.interval / (1f + 2 * d.haste), now.interval, 1e-4f);
        Assert.AreNotEqual(JsonUtility.ToJson(before), JsonUtility.ToJson(now), "atributo decorativo");
        Assert.AreNotEqual(JsonUtility.ToJson(before), JsonUtility.ToJson(promised));
        AttributeScore score = a.State.Attributes.First(s => s.Def.id == id);
        Assert.AreEqual(2, score.Spent);
        Assert.AreEqual(score.Base + 2, score.Total);
    }

    [Test]
    public void CustoSobeEOsPontosAcabam()
    {
        LocalAuthority a = New(level: 6); // 15 pontos
        int step = tables.Points.costStep;
        for (int i = 0; i < step; i++) { Assert.AreEqual(1, a.State.CostOf("forca")); Assert.AreEqual(Refusal.None, a.Raise("forca")); }
        Assert.AreEqual(2, a.State.CostOf("forca"));
        while (a.State.Points >= 2) Assert.AreEqual(Refusal.None, a.Raise("forca"));
        int left = a.State.Points, attack = a.State.Stats.attack;
        Assert.AreEqual(Refusal.NoPoints, a.Raise("forca"));
        Assert.AreEqual(left, a.State.Points);
        Assert.AreEqual(attack, a.State.Stats.attack);
    }

    [Test]
    public void IntelectoFicaReservadoEAtributoDesconhecidoERecusado()
    {
        LocalAuthority a = New(level: 5);
        foreach (string id in new[] { "intelecto", "nada", "", null }) Assert.AreEqual(Refusal.UnknownAttribute, a.Raise(id));
        Assert.AreEqual(12, a.State.Points);
        Assert.IsFalse(a.State.Attributes.Any(s => s.Def.id == "intelecto"));
    }

    [Test]
    public void VelocidadeDeAtaqueTemLimite()
    {
        tables.Attributes.First(a => a.id == "agilidade").haste = 5f;
        LocalAuthority a = New(level: 5);
        a.Raise("agilidade");
        Assert.AreEqual(CombatRules.FastestStrike, a.State.Stats.interval);
    }

    // ---------- drops
    [Test]
    public void CadaMonstroTemSeusItensEChancesValidas()
    {
        Assert.AreEqual(3, tables.Bounties.Count);
        var first = new HashSet<string>();
        foreach (var b in tables.Bounties)
        {
            Assert.Greater(b.Value.exp, 0, b.Key);
            foreach (Loot l in b.Value.loot) { Assert.IsTrue(tables.Items.ContainsKey(l.item), l.item); Assert.That(l.chance, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f)); }
            Assert.IsTrue(first.Add(b.Value.loot[0].item), "o item principal precisa ser proprio de cada monstro");
        }
    }

    [Test]
    public void SorteioRespeitaAsChances()
    {
        Loot[] table = tables.Bounties["mob_brotolho"].loot;
        Assert.AreEqual(table.Length, Loot.Roll(table, new Always(0f)).Count);
        Assert.AreEqual(0, Loot.Roll(table, new Always(0.999f)).Count);
        var dice = new Dice(5);
        int hits = Enumerable.Range(0, 20000).Sum(_ => Loot.Roll(table, dice).Count(i => i == table[0].item));
        Assert.That(hits / 20000f, Is.EqualTo(table[0].chance).Within(0.02f));
    }

    [Test]
    public void ItemDoChaoSoPodeSerPegoUmaVez()
    {
        LocalAuthority a = New();
        Reward r = a.Defeat("mob_brotolho");
        Assert.AreEqual(tables.Bounties["mob_brotolho"].exp, a.State.Exp);
        Assert.AreEqual(Refusal.None, a.PickUp(r.drops[0].id));
        Assert.AreEqual(Refusal.UnknownDrop, a.PickUp(r.drops[0].id));
        a.Expire(r.drops[1].id);
        Assert.AreEqual(Refusal.UnknownDrop, a.PickUp(r.drops[1].id));
        Assert.AreEqual(Refusal.UnknownDrop, a.PickUp(12345));
        Assert.AreEqual(1, a.State.Count(r.drops[0].item));
    }

    // ---------- mochila
    [Test]
    public void MochilaEmpilhaERespeitaLimites()
    {
        var b = new Bag();
        Assert.IsTrue(b.Add("a", 60));
        Assert.IsTrue(b.Add("a", 39));
        Assert.AreEqual(1, b.Stacks.Count);
        Assert.IsFalse(b.Add("a", 1), "pilha cheia");
        for (int i = 1; i < Bag.Slots; i++) Assert.IsTrue(b.Add("i" + i, 1));
        Assert.IsFalse(b.Add("novo", 1), "sem espaco");
        Assert.IsFalse(b.Remove("a", 100));
        Assert.AreEqual(99, b.Count("a"));
        Assert.IsTrue(b.Remove("a", 99));
        Assert.IsTrue(b.Add("novo", 1));
        Assert.IsFalse(b.Add("x", 0));
        Assert.IsFalse(b.Remove("novo", -1));
    }

    [Test]
    public void ItemContinuaNoChaoComAMochilaCheia()
    {
        LocalAuthority a = New();
        for (int i = 0; i < Bag.MaxStack; i++) Assert.AreEqual(Refusal.None, a.PickUp(a.Defeat("mob_brotolho").drops[0].id));
        int extra = a.Defeat("mob_brotolho").drops[0].id;
        Assert.AreEqual(Refusal.BagFull, a.PickUp(extra));
        Assert.AreEqual(Refusal.BagFull, a.PickUp(extra), "o item nao pode sumir");
    }

    [Test]
    public void OrganizarEDescartarNaoPerdemOutrosItens()
    {
        LocalAuthority a = New(items: new[] { "folha", "espada_ferro", "pocao", "malha" });
        a.SortBag();
        CollectionAssert.AreEqual(new[] { "pocao", "espada_ferro", "malha", "folha" }, a.State.Items.Select(s => s.item));
        Assert.AreEqual(Refusal.NotOwned, a.Discard("folha", 2));
        Assert.AreEqual(Refusal.NotOwned, a.Discard("folha", -1));
        Assert.AreEqual(Refusal.None, a.Discard("folha", 1));
        Assert.AreEqual(3, a.State.Items.Count);
    }

    // ---------- equipamento
    [Test]
    public void EquiparTrocaPecaEMudaAtributos()
    {
        LocalAuthority a = New(level: 5, items: new[] { "espada_ferro", "malha" });
        int attack = a.State.Stats.attack, hp = a.State.Stats.maxHp;
        Assert.AreEqual(Refusal.None, a.Wear("espada_ferro"));
        Assert.AreEqual(attack + tables.Items["espada_ferro"].attack, a.State.Stats.attack);
        Assert.AreEqual(1, a.State.Count("espada_treino"), "a anterior volta para a mochila");
        Assert.AreEqual(0, a.State.Count("espada_ferro"));
        Assert.AreEqual(Refusal.None, a.Wear("malha"));
        Assert.AreEqual(hp + tables.Items["malha"].maxHp, a.State.Stats.maxHp);
        Assert.AreEqual(Refusal.None, a.TakeOff(ItemKind.Armor));
        Assert.AreEqual(hp, a.State.Stats.maxHp);
        Assert.AreEqual(Refusal.NotOwned, a.TakeOff(ItemKind.Armor));
    }

    [Test]
    public void EquiparRecusaNivelBaixoItemAusenteEMaterial()
    {
        LocalAuthority a = New(items: new[] { "espada_aco", "folha" });
        Assert.AreEqual(Refusal.LevelTooLow, a.Wear("espada_aco"));
        Assert.AreEqual(Refusal.NotOwned, a.Wear("espada_treino"));
        Assert.AreEqual(Refusal.NotUsable, a.Wear("folha"));
        Assert.AreEqual(Refusal.UnknownItem, a.Wear("inexistente"));
        Assert.AreEqual("espada_treino", a.State.Worn(ItemKind.Weapon).id);
    }

    // ---------- pocoes
    [Test]
    public void PocaoCuraConsomeETemIntervalo()
    {
        LocalAuthority a = New(items: "pocao");
        Assert.AreEqual(Refusal.None, a.Consume("pocao", out int heal));
        Assert.AreEqual(tables.Items["pocao"].heal, heal);
        Assert.AreEqual(Refusal.NotOwned, a.Consume("pocao", out heal));
        Assert.AreEqual(0, heal);
        var f = new Fighter(new Stats { maxHp = 120 }, 20); // sem recuperacao natural
        Assert.IsTrue(f.CanHeal);
        Assert.AreEqual(60, f.Heal(60));
        Assert.IsFalse(f.CanHeal, "intervalo entre pocoes");
        f.Tick(1.01f);
        Assert.AreEqual(40, f.Heal(500), "nao passa do maximo");
        f.Tick(1.01f);
        Assert.IsFalse(f.CanHeal, "vida cheia");
    }

    // ---------- comercio
    [Test]
    public void ComprarEVenderMovemDinheiroEItens()
    {
        LocalAuthority a = New(gold: 100);
        int price = tables.Items["pocao"].price;
        Assert.AreEqual(Refusal.None, a.Buy("Sábia Nerith", "pocao", 3));
        Assert.AreEqual(100 - 3 * price, a.State.Gold);
        Assert.AreEqual(Refusal.NotEnoughGold, a.Buy("Sábia Nerith", "pocao", 3));
        Assert.AreEqual(3, a.State.Count("pocao"));
        int before = a.State.Gold;
        Assert.AreEqual(Refusal.None, a.Sell("Sábia Nerith", "pocao", 2));
        Assert.AreEqual(before + 2 * tables.Shops["Sábia Nerith"].Offer(tables.Items["pocao"]), a.State.Gold);
        Assert.AreEqual(Refusal.NotOwned, a.Sell("Sábia Nerith", "pocao", 2));
    }

    [Test]
    public void ComercioRecusaPedidosInvalidos()
    {
        LocalAuthority a = New(gold: int.MaxValue, items: "folha");
        Assert.AreEqual(Refusal.ShopRefuses, a.Buy("Sábia Nerith", "espada_aco", 1), "nao esta a venda ali");
        Assert.AreEqual(Refusal.ShopRefuses, a.Buy("Ninguem", "pocao", 1));
        Assert.AreEqual(Refusal.ShopRefuses, a.Buy("Sábia Nerith", "pocao", -5));
        Assert.AreEqual(Refusal.ShopRefuses, a.Sell("Sábia Nerith", "folha", 0));
        Assert.AreEqual(Refusal.ShopRefuses, a.Sell("Rurik", "folha", 1), "Rurik so compra cogumelos");
        Assert.AreNotEqual(Refusal.None, a.Buy("Sábia Nerith", "pocao", int.MaxValue), "sem estouro de conta");
        Assert.AreEqual(int.MaxValue, a.State.Gold);
        Assert.AreEqual(Refusal.None, a.Sell("Sábia Nerith", "folha", 1));
        Assert.AreEqual(int.MaxValue, a.State.Gold, "o dinheiro nao da a volta");
    }

    [Test]
    public void NenhumaRevendaDaLucro()
    {
        foreach (Shop s in tables.Shops.Values)
            foreach (Item i in tables.Items.Values.Where(s.Wants)) Assert.Less(s.Offer(i), i.price, s.npc + " " + i.id);
        foreach (Shop s in tables.Shops.Values)
            foreach (string id in s.sells.Concat(s.buys)) Assert.IsTrue(tables.Items.ContainsKey(id), s.npc + " " + id);
    }

    // ---------- gravacao
    private static CharacterSave Parse(int version, string json) => GameData.ParseSave(version, json);

    [Test]
    public void GravarELerDevolveOMesmoPersonagem()
    {
        LocalAuthority a = New(gold: 900, level: 5, dice: 0f, items: new[] { "espada_ferro", "malha", "pocao" });
        a.Wear("espada_ferro"); a.Wear("malha"); a.Defeat("mob_musgorra");
        var file = new SaveFile(Path.Combine(folder, "p.sav"));
        file.Write(JsonUtility.ToJson(a.Snapshot(77)));
        Assert.AreEqual(LoadOutcome.Loaded, file.Read(Parse, out CharacterSave s));
        var b = new LocalAuthority(tables, s, () => new Always(0f));
        Assert.AreEqual(77, s.hp);
        Assert.AreEqual(a.State.Level, b.State.Level);
        Assert.AreEqual(a.State.Exp, b.State.Exp);
        Assert.AreEqual(a.State.Gold, b.State.Gold);
        Assert.AreEqual("espada_ferro", b.State.Worn(ItemKind.Weapon).id);
        Assert.AreEqual("malha", b.State.Worn(ItemKind.Armor).id);
        CollectionAssert.AreEqual(a.State.Items.Select(i => i.item + i.count), b.State.Items.Select(i => i.item + i.count));
        Assert.AreEqual(a.State.Stats.attack, s.attributes.attack, "atributos tambem vao no arquivo");
        Assert.AreEqual(a.State.Stats.attack, b.State.Stats.attack);
        Assert.IsFalse(File.Exists(file.FilePath + ".tmp"));
    }

    [Test]
    public void ArquivoDanificadoUsaACopiaEPreservaOOriginal([Values("", "lixo", "SOLVERDE 1 00000000\n{}", "corte")] string damage)
    {
        var file = new SaveFile(Path.Combine(folder, "p.sav"));
        file.Write(JsonUtility.ToJson(new CharacterSave { level = 3 }));
        file.Write(JsonUtility.ToJson(new CharacterSave { level = 4 }));
        if (damage == "corte") { byte[] all = File.ReadAllBytes(file.FilePath); File.WriteAllBytes(file.FilePath, all.Take(all.Length / 2).ToArray()); }
        else File.WriteAllText(file.FilePath, damage);
        Assert.AreEqual(LoadOutcome.FromBackup, file.Read(Parse, out CharacterSave s));
        Assert.AreEqual(3, s.level);
        Assert.AreEqual(1, Directory.GetFiles(folder, "*.invalido").Length);
        file.Write(JsonUtility.ToJson(s));
        Assert.AreEqual(LoadOutcome.Loaded, file.Read(Parse, out s));
    }

    [Test]
    public void SemArquivoOuSemCopiaValidaComecaDoZero()
    {
        var file = new SaveFile(Path.Combine(folder, "p.sav"));
        Assert.AreEqual(LoadOutcome.New, file.Read(Parse, out CharacterSave s));
        Directory.CreateDirectory(folder);
        File.WriteAllText(file.FilePath, "lixo");
        Assert.AreEqual(LoadOutcome.Unreadable, file.Read(Parse, out s));
        Assert.IsNull(s);
        Assert.AreEqual(1, Directory.GetFiles(folder, "*.invalido").Length);
    }

    [Test]
    public void VersaoFuturaNaoEAbertaNemApagada()
    {
        var file = new SaveFile(Path.Combine(folder, "p.sav"));
        file.Write("{}");
        string text = File.ReadAllText(file.FilePath);
        File.WriteAllText(file.FilePath, text.Replace($"SOLVERDE {SaveFile.Version} ", "SOLVERDE 999 "));
        Assert.AreEqual(LoadOutcome.Unreadable, file.Read(Parse, out CharacterSave _));
        StringAssert.Contains("SOLVERDE 999", File.ReadAllText(Directory.GetFiles(folder, "*.invalido").Single()));
    }

    [Test]
    public void ValoresAbsurdosSaoCorrigidosAoCarregar()
    {
        var save = new CharacterSave { level = 9999, exp = -5, gold = -100, weapon = "folha", armor = "nao_existe", items = new List<Stack> { new Stack { item = "nao_existe", count = 5 }, new Stack { item = "folha", count = 5000 }, new Stack { item = "pocao", count = -3 } } };
        var c = new Character(tables, save);
        Assert.AreEqual(Warrior.growth.maxLevel, c.Level);
        Assert.AreEqual(0, c.Gold);
        Assert.IsNull(c.Worn(ItemKind.Weapon));
        Assert.AreEqual(1, c.Items.Count);
        Assert.AreEqual(Bag.MaxStack, c.Count("folha"));
    }

    // ---------- equilibrio
    [Test]
    public void PrimeiraEspadaSaiEmPoucosMinutosDeCaca()
    {
        var a = new LocalAuthority(tables, new CharacterSave { gold = 50 }, () => shared);
        int kills = 0;
        while (kills < 500 && (a.State.Gold < tables.Items["espada_ferro"].price || a.State.Level < 2))
        {
            foreach (Drop d in a.Defeat("mob_brotolho").drops) { a.PickUp(d.id); a.Sell("Ferreiro Dorn", d.item, 1); }
            kills++;
        }
        TestContext.WriteLine($"{kills} Brotolhos, nivel {a.State.Level}");
        Assert.That(kills, Is.InRange(10, 45));
    }
    private readonly IDice shared = new Dice(11);
}
