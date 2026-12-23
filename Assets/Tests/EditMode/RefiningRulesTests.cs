using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;

/// <summary>Refino: custo, chance, falha sem perda da peca, passagem de grau e gravacao.</summary>
public class RefiningRulesTests
{
    private class Always : IDice { public float Value; public float Roll() => Value; }

    private const string Dorn = "Ferreiro Dorn";
    private GameTables tables;
    private Always dice;

    [SetUp]
    public void Prepare() { tables = GameData.Load().Tables; dice = new Always(); }

    private static List<Stack> Bag(params (string item, int count)[] items) => items.Select(i => new Stack { item = i.item, count = i.count }).ToList();
    private LocalAuthority New(CharacterSave save) => new LocalAuthority(tables, save, () => dice);
    private LocalAuthority Rich(string weapon = "espada_ferro", params (string, int)[] more) => New(new CharacterSave { classId = "guerreiro", level = 7, classLevel = 7, gold = 5000, weapon = weapon, items = Bag(more.Concat(new[] { ("basalto", 60), ("nucleo", 9) }).ToArray()) });
    private static string Sword(LocalAuthority a) => a.State.Worn(ItemKind.Weapon).id;

    [Test]
    public void DadosDoRefinoSaoCoerentes()
    {
        Refining r = tables.Refining;
        Assert.IsTrue(tables.Shops.ContainsKey(r.npc));
        Assert.That(r.steps.Length, Is.InRange(3, 5));
        Assert.AreEqual(1f, r.steps[0].chance, "o primeiro grau e garantido");
        for (int i = 0; i < r.steps.Length; i++)
        {
            RefineStep s = r.steps[i];
            Assert.Greater(s.gold, 0); Assert.IsNotEmpty(s.needs);
            foreach (Stack n in s.needs) { Assert.AreEqual(ItemKind.Material, tables.Items[n.item].kind); Assert.Greater(n.count, 0); }
            if (i == 0) continue;
            Assert.Greater(s.gold, r.steps[i - 1].gold);
            Assert.That(s.chance, Is.GreaterThan(0f).And.LessThanOrEqualTo(r.steps[i - 1].chance));
        }
        Assert.IsTrue(tables.Items.Values.Where(i => !i.Wearable).All(i => tables.Refining.Next(i) == null), "so equipamento");
        foreach (Item i in tables.Items.Values.Where(i => i.Grade == 0 && r.Next(i) != null))
            for (int g = 1; g <= r.steps.Length; g++)
            {
                Item up = tables.Items[Refining.Id(i.id, g)];
                Assert.AreEqual((i.name + " +" + g, i.kind, i.level, i.price, i.id, g), (up.name, up.kind, up.level, up.price, up.Origin, up.Grade));
                Assert.AreEqual(g * (i.refine.attack + i.refine.maxHp + i.refine.evasion), up.attack + up.maxHp + up.evasion - i.attack - i.maxHp - i.evasion);
                Assert.AreSame(ItemArt.Current.Icon(i.id), ItemArt.Current.Icon(up.id));
            }
    }

    /// <summary>Como o grau passa de uma peca para outra, basta que a mais nova ganhe da antiga em qualquer grau igual.</summary>
    [Test]
    public void PecaNovaEhMelhorQueAAntigaNoMesmoGrau()
    {
        foreach ((string old, string next) in new[] { ("espada_ferro", "espada_aco"), ("espada_aco", "lamina_clararrio"), ("colete", "malha"), ("malha", "peitoral_alvorecer"), ("broquel", "guarda_folha") })
            for (int g = 0; g <= tables.Refining.steps.Length; g++)
            {
                Item a = tables.Items[Refining.Id(old, g)], b = tables.Items[Refining.Id(next, g)];
                Assert.Greater(b.attack + b.defense + b.maxHp, a.attack + a.defense + a.maxHp, b.name);
                Assert.IsTrue(b.attack >= a.attack && b.defense >= a.defense && b.maxHp >= a.maxHp, b.name);
            }
    }

    [Test]
    public void RefinarVestidoCobraEMelhoraOsNumeros()
    {
        LocalAuthority a = Rich();
        int attack = a.State.Stats.attack;
        RefineStep s = tables.Refining.steps[0];
        RefineResult r = a.Refine(Dorn, "espada_ferro", true);
        Assert.AreEqual((Refusal.None, true, "espada_ferro+1"), (r.refusal, r.success, r.item));
        Assert.AreEqual("espada_ferro+1", Sword(a));
        Assert.AreEqual(5000 - s.gold, a.State.Gold);
        Assert.AreEqual(60 - s.needs[0].count, a.State.Count("basalto"));
        Assert.Greater(a.State.Stats.attack, attack);
    }

    [Test]
    public void FalhaCobraMasNuncaTiraAPecaNemOGrau()
    {
        LocalAuthority a = Rich();
        a.Refine(Dorn, "espada_ferro", true); a.Refine(Dorn, "espada_ferro+1", true);
        Assert.AreEqual("espada_ferro+2", Sword(a));
        int gold = a.State.Gold, shards = a.State.Count("basalto"), attack = a.State.Stats.attack;
        RefineStep third = tables.Refining.steps[2];
        Assert.Less(third.chance, 1f);
        dice.Value = third.chance; // o primeiro valor que falha
        RefineResult r = a.Refine(Dorn, "espada_ferro+2", true);
        Assert.AreEqual((Refusal.None, false, "espada_ferro+2"), (r.refusal, r.success, r.item));
        Assert.AreEqual("espada_ferro+2", Sword(a));
        Assert.AreEqual(attack, a.State.Stats.attack);
        Assert.AreEqual((gold - third.gold, shards - third.needs[0].count), (a.State.Gold, a.State.Count("basalto")));
        dice.Value = third.chance - 0.01f;
        Assert.IsTrue(a.Refine(Dorn, "espada_ferro+2", true).success);
    }

    [Test]
    public void VaiAteOMaximoEPara()
    {
        LocalAuthority a = Rich();
        for (int g = 0; g < tables.Refining.steps.Length; g++) Assert.IsTrue(a.Refine(Dorn, Sword(a), true).success);
        int gold = a.State.Gold;
        Assert.AreEqual(Refusal.RefineAtMax, a.Refine(Dorn, Sword(a), true).refusal);
        Assert.AreEqual(gold, a.State.Gold);
    }

    [Test]
    public void PedidosInvalidosNaoGastamNada()
    {
        LocalAuthority a = Rich("espada_ferro", ("amuleto_folha", 1));
        string before = JsonUtility.ToJson(a.Snapshot(1));
        Assert.AreEqual(Refusal.ShopRefuses, a.Refine("Rurik", "espada_ferro", true).refusal);
        Assert.AreEqual(Refusal.UnknownItem, a.Refine(Dorn, "nada", true).refusal);
        Assert.AreEqual(Refusal.UnknownItem, a.Refine(Dorn, null, true).refusal);
        Assert.AreEqual(Refusal.UnknownItem, a.Refine(Dorn, "espada_ferro+99", true).refusal);
        Assert.AreEqual(Refusal.NotOwned, a.Refine(Dorn, "espada_ferro", false).refusal, "esta no corpo, nao na mochila");
        Assert.AreEqual(Refusal.NotOwned, a.Refine(Dorn, "espada_ferro+2", true).refusal);
        Assert.AreEqual(Refusal.NotRefinable, a.Refine(Dorn, "basalto", false).refusal);
        Assert.AreEqual(Refusal.NotRefinable, a.Refine(Dorn, "amuleto_folha", false).refusal);
        Assert.AreEqual(before, JsonUtility.ToJson(a.Snapshot(1)));
        LocalAuthority poor = New(new CharacterSave { classId = "guerreiro", gold = 0, weapon = "espada_ferro", items = Bag(("basalto", 5)) }), empty = New(new CharacterSave { classId = "guerreiro", gold = 500, weapon = "espada_ferro" });
        Assert.AreEqual(Refusal.NotEnoughGold, poor.Refine(Dorn, "espada_ferro", true).refusal);
        Assert.AreEqual(5, poor.State.Count("basalto"));
        Assert.AreEqual(Refusal.NoMaterial, empty.Refine(Dorn, "espada_ferro", true).refusal);
        Assert.AreEqual(500, empty.State.Gold);
    }

    [Test]
    public void NaMochilaMelhoraUmaSoEExigeLugar()
    {
        LocalAuthority a = Rich("espada_treino", ("espada_ferro", 2));
        Assert.IsTrue(a.Refine(Dorn, "espada_ferro", false).success);
        Assert.AreEqual((1, 1), (a.State.Count("espada_ferro"), a.State.Count("espada_ferro+1")));
        // mochila cheia: com duas iguais nao ha onde por a melhorada; com uma so, ela troca de lugar consigo mesma
        string[] fill = tables.Items.Values.Where(i => i.Origin != "espada_ferro" && i.id != "basalto").Select(i => i.id).Take(Solverde.Rules.Bag.Slots - 2).ToArray();
        foreach (int count in new[] { 2, 1 })
        {
            a = New(new CharacterSave { classId = "guerreiro", gold = 500, weapon = "espada_treino", items = Bag(fill.Select(f => (f, 1)).Append(("basalto", 9)).Append(("espada_ferro", count)).ToArray()) });
            RefineResult r = a.Refine(Dorn, "espada_ferro", false);
            Assert.AreEqual(count == 2 ? Refusal.BagFull : Refusal.None, r.refusal);
            Assert.AreEqual(count == 2 ? 9 : 8, a.State.Count("basalto"));
            Assert.AreEqual(count == 2 ? 500 : 500 - tables.Refining.steps[0].gold, a.State.Gold);
        }
    }

    [Test]
    public void GrauPassaParaAPecaNovaSemSobrarCopia()
    {
        LocalAuthority a = Rich("espada_ferro", ("espada_aco", 1), ("colete", 1));
        a.Refine(Dorn, "espada_ferro", true); a.Refine(Dorn, "espada_ferro+1", true);
        int gold = a.State.Gold;
        Assert.AreEqual(Refusal.NotRefinable, a.Inherit(Dorn, "espada_ferro+2", true, "colete", false), "outro lugar do corpo");
        Assert.AreEqual(Refusal.ShopRefuses, a.Inherit("Rurik", "espada_ferro+2", true, "espada_aco", false));
        Assert.AreEqual(Refusal.NotRefinable, a.Inherit(Dorn, "espada_aco", false, "espada_ferro+2", true), "nunca perde grau");
        Assert.AreEqual(Refusal.UnknownItem, a.Inherit(Dorn, null, true, "espada_aco", false));
        Assert.AreEqual(gold, a.State.Gold);
        Assert.AreEqual(Refusal.None, a.Inherit(Dorn, "espada_ferro+2", true, "espada_aco", false));
        Assert.AreEqual(("espada_ferro", 1, 0), (Sword(a), a.State.Count("espada_aco+2"), a.State.Count("espada_aco")));
        Assert.AreEqual(gold - tables.Refining.InheritCost(tables.Items["espada_aco"]), a.State.Gold);
        Assert.AreEqual(Refusal.NotRefinable, a.Inherit(Dorn, "espada_ferro", true, "espada_aco+2", false));
    }

    [Test]
    public void PassarGrauComMochilaCheiaEhTudoOuNada()
    {
        string[] fill = tables.Items.Values.Where(i => i.kind != ItemKind.Weapon).Select(i => i.id).Take(Solverde.Rules.Bag.Slots - 1).ToArray();
        LocalAuthority a = New(new CharacterSave { classId = "guerreiro", level = 7, classLevel = 7, gold = 500, weapon = "espada_ferro", grades = new List<AttributeValue> { new AttributeValue { id = ItemKind.Weapon, value = 2 } }, items = Bag(fill.Select(f => (f, 1)).Append(("espada_aco", 2)).ToArray()) });
        string before = JsonUtility.ToJson(a.Snapshot(1));
        Assert.AreEqual(Refusal.BagFull, a.Inherit(Dorn, "espada_ferro+2", true, "espada_aco", false));
        Assert.AreEqual(before, JsonUtility.ToJson(a.Snapshot(1)));
    }

    [Test]
    public void DornCompraPecaRefinadaPeloPrecoDaComum()
    {
        foreach (Shop s in tables.Shops.Values)
            foreach (Item i in tables.Items.Values.Where(i => i.Grade > 0))
            {
                Assert.AreEqual(s.Wants(tables.Items[i.Origin]), s.Wants(i), s.npc + " " + i.id);
                Assert.AreEqual(s.Offer(tables.Items[i.Origin]), s.Offer(i));
                CollectionAssert.DoesNotContain(s.sells, i.id);
            }
    }

    // ---------- gravacao
    [Test]
    public void GrausVoltamDoArquivo()
    {
        string folder = Path.Combine(Application.temporaryCachePath, "refino_" + Guid.NewGuid().ToString("N"));
        try
        {
            LocalAuthority a = Rich("espada_ferro", ("malha", 2));
            a.Refine(Dorn, "espada_ferro", true); a.Refine(Dorn, "malha", false);
            var file = new SaveFile(Path.Combine(folder, "p.sav"));
            string written = JsonUtility.ToJson(a.Snapshot(80));
            file.Write(written);
            Assert.AreEqual(LoadOutcome.Loaded, file.Read(GameData.Load().ParseSave, out CharacterSave back));
            // quem nao conhece o refino le so ids comuns: nenhuma peca some numa versao anterior do jogo
            Assert.IsTrue(back.items.All(s => !s.item.Contains("+")) && back.weapon == "espada_ferro");
            LocalAuthority b = New(back);
            Assert.AreEqual(("espada_ferro+1", 1, 1), (Sword(b), b.State.Count("malha"), b.State.Count("malha+1")));
            Assert.AreEqual(JsonUtility.ToJson(a.State.Stats), JsonUtility.ToJson(b.State.Stats));
            Assert.AreEqual(written, JsonUtility.ToJson(b.Snapshot(80)));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    [Test]
    public void ArquivoSemRefinoOuComGrauInvalidoNaoPerdePecas()
    {
        CharacterSave old = GameData.Load().ParseSave(2, "{\"classId\":\"guerreiro\",\"level\":5,\"weapon\":\"espada_ferro\",\"items\":[{\"item\":\"malha\",\"count\":1}]}");
        LocalAuthority a = New(old);
        Assert.AreEqual(("espada_ferro", 1), (Sword(a), a.State.Count("malha")));
        CharacterSave odd = GameData.Load().ParseSave(2, "{\"classId\":\"guerreiro\",\"level\":5,\"weapon\":\"espada_ferro\",\"grades\":[{\"id\":\"arma\",\"value\":3},{\"id\":\"" + ItemKind.Weapon + "\",\"value\":999}],\"items\":[{\"item\":\"malha\",\"count\":1,\"grade\":-4},{\"item\":\"folha\",\"count\":3,\"grade\":2}]}");
        a = New(odd);
        Assert.AreEqual((Refining.Id("espada_ferro", tables.Refining.steps.Length), 1, 3), (Sword(a), a.State.Count("malha"), a.State.Count("folha")));
    }
}
