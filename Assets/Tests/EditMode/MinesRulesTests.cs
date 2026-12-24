using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>Regras que chegaram com as Minas: elementos, corredor do martelo, couraca, peconha, bau, antidoto e passagem guardada.</summary>
public class MinesRulesTests
{
    private class Fixed : IDice { public float v = 0.5f; public float Roll() => v; }
    private static readonly GameTables Tables = GameData.Load().Tables;
    private static readonly CombatData Data = CombatData.Load();
    private static LocalAuthority Hero(CharacterSave s) { s.classId = s.classId == "" ? "guerreiro" : s.classId; return new LocalAuthority(Tables, s, () => new Fixed()); }

    [TestCase("fogo", 1.5f, 1f, 1f, 0.5f)] [TestCase("terra", 1f, 1.5f, 1f, 1f)] [TestCase("vento", 0.5f, 1f, 1f, 1.5f)] [TestCase("", 1f, 1f, 1f, 1f)]
    public void TabelaDeElementos(string by, float earth, float wind, float poison, float water)
    {
        Assert.AreEqual(new[] { earth, wind, poison, water }, new[] { "terra", "vento", "veneno", "agua" }.Select(on => Elements.Rate(by, on)).ToArray());
        Stats a = new Stats { attack = 100, element = by }, t = new Stats { element = "terra" };
        Assert.AreEqual((int)System.Math.Round(100 * earth), CombatRules.Damage(a, t, false, 0.5f));
    }

    [Test]
    public void FlechaEscolhidaDaOElementoDoTiro()
    {
        LocalAuthority a = Hero(new CharacterSave { classId = "arqueiro", level = 12, weapon = "arco_curto", items = new List<Stack> { new Stack { item = "flecha_comum", count = 5 }, new Stack { item = "flecha_incendiaria", count = 5 }, new Stack { item = "flecha_espinho", count = 5 } } });
        a.Wear("flecha_comum"); Assert.AreEqual("", a.State.Stats.element);
        a.Wear("flecha_incendiaria"); Assert.AreEqual("fogo", a.State.Stats.element);
        a.Wear("flecha_espinho"); Assert.AreEqual("terra", a.State.Stats.element);
        Assert.IsTrue(string.IsNullOrEmpty(Hero(new CharacterSave { level = 12, weapon = "espada_larga" }).State.Stats.element), "espada e neutra");
    }

    [Test]
    public void MarteloAtingeSoOCorredor()
    {
        MobSkill m = Data.Monster("mob_kargath").skills.First(s => s.id == "martelo");
        Assert.IsTrue(m.Line && m.Area && !m.Aimed);
        Assert.IsTrue(m.Catches(4.9f, 0f, 1f, 0f)); Assert.IsTrue(m.Catches(2f, 0.7f, 1f, 0f));
        Assert.IsFalse(m.Catches(5.2f, 0f, 1f, 0f), "alem do fim"); Assert.IsFalse(m.Catches(2f, 0.9f, 1f, 0f), "um passo para o lado"); Assert.IsFalse(m.Catches(-1f, 0f, 1f, 0f), "atras dele");
        Assert.IsTrue(m.Catches(2f, 2f * Ground.Flat, 1f, Ground.Flat), "vale na diagonal");
    }

    [Test]
    public void MarteloAtordoaECouracaCaiComAAfronta()
    {
        Fighter k = Data.Monster("mob_kargath").NewFighter(), hero = new Fighter(new Stats { maxHp = 9999, defense = 40 });
        Assert.IsTrue(k.Boss);
        MobSkill[] skills = Data.Monster("mob_kargath").skills;
        Assert.Greater(k.Afflict(hero, new Fixed(), skills[0]).Damage, 0);
        Assert.IsTrue(hero.Stunned);
        hero.Tick(1.6f); Assert.IsFalse(hero.Stunned);
        k.Apply(new Effect(skills[1])); Assert.AreEqual(1.3f, k.Armor, 0.001f);
        Assert.AreEqual(0, k.Afflict(hero, new Fixed(), skills[1]).Damage, "puxar nao machuca");
        k.Soften(); Assert.AreEqual(1f, k.Armor, 0.001f);
    }

    [Test]
    public void PeconhaSoVemDeGolpeQueAcertaEOAntidotoCura()
    {
        Fighter mob = Data.Monster("mob_rastejador").NewFighter(), hero = new Fighter(new Stats { maxHp = 5000 });
        mob.Strike(hero, new Fixed { v = 0.5f }); Assert.IsFalse(hero.Poisoned, "a chance e de 30%");
        mob.Strike(hero, new Fixed { v = 0.1f }); Assert.IsTrue(hero.Poisoned);
        hero.Cure(); Assert.IsFalse(hero.Poisoned);
        Assert.IsNull(Data.Monster("mob_brotolho").Venom, "quem nao tem nao ganha");
        Assert.IsTrue(Tables.Items["antidoto"].cure);
    }

    [Test]
    public void DadosDasMinasSeguemAFicha()
    {
        MonsterData bat = Data.Monster("mob_morcego"), crawler = Data.Monster("mob_rastejador"), golem = Data.Monster("mob_golem"), guard = Data.Monster("mob_sentinela"), boss = Data.Monster("mob_kargath");
        Assert.AreEqual(MonsterTraits.Aggressive | MonsterTraits.Assist, bat.Traits);
        Assert.AreEqual(MonsterTraits.Aggressive | MonsterTraits.Looter, crawler.Traits);
        Assert.AreEqual(MonsterTraits.None, golem.Traits);
        Assert.AreEqual(MonsterTraits.Aggressive | MonsterTraits.Detector | MonsterTraits.Assist | MonsterTraits.Lurker, guard.Traits);
        Assert.AreEqual(3f, guard.sight, "a emboscada comeca a tres tiles");
        Assert.AreEqual(new[] { "vento", "veneno", "terra", "agua", "terra" }, new[] { bat, crawler, golem, guard, boss }.Select(m => m.stats.element).ToArray());
        MapZone[] zones = MapData.Parse(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Maps/minas_de_solverde")).zones;
        Assert.AreEqual(new[] { 12, 10, 10, 8, 1 }, new[] { bat, crawler, golem, guard, boss }.Select(m => zones.Where(z => z.monster == m.id).Sum(z => z.max)).ToArray());
        Assert.IsTrue(Tables.Skills["foco"].ranks.All(r => new Fighter(new Stats { maxHp = 1 }) is Fighter f && Reveals(f, r)), "o Foco revela de longe");
    }
    private static bool Reveals(Fighter f, SkillRank r) { f.Apply(new Effect("foco", r)); return f.Keen > 6f; }

    [Test]
    public void ChefeVencidoFicaGravadoERendeExperienciaDeClassePropria()
    {
        LocalAuthority a = Hero(new CharacterSave { level = 17, classLevel = 17 });
        Assert.IsFalse(a.State.Slew("mob_kargath"));
        CharacterSave before = a.Snapshot(1);
        a.Defeat("mob_kargath"); a.Defeat("mob_golem");
        CharacterSave after = a.Snapshot(1);
        Assert.AreEqual(2400 + 235, after.exp - before.exp); Assert.AreEqual(1800 + 235, after.classExp - before.classExp);
        Assert.AreEqual(new[] { "mob_kargath" }, after.trophies.ToArray(), "so chefes viram trofeu");
        Assert.IsTrue(Hero(after).State.Slew("mob_kargath"), "vale depois de carregar");
        after.trophies = null; after.chest = null;
        Assert.IsFalse(Hero(after).State.Slew("mob_kargath"), "arquivo antigo, sem os campos novos");
    }

    [Test]
    public void BauGuardaDevolveENaoPerdeNada()
    {
        const string Breno = "Mercador Breno";
        LocalAuthority a = Hero(new CharacterSave { level = 5, items = new List<Stack> { new Stack { item = "basalto", count = 7 }, new Stack { item = "espada_ferro", count = 1, grade = 2 } } });
        Assert.AreEqual(Refusal.ShopRefuses, a.Store("Pípia", "basalto", 1), "so quem tem bau");
        Assert.AreEqual(Refusal.NotOwned, a.Store(Breno, "basalto", 8));
        Assert.AreEqual(Refusal.None, a.Store(Breno, "basalto", 7)); Assert.AreEqual(Refusal.None, a.Store(Breno, "espada_ferro+2", 1));
        Assert.AreEqual(0, a.State.Items.Count);
        a = Hero(a.Snapshot(1));
        Assert.AreEqual(7, a.State.Stored.First(s => s.item == "basalto").count);
        Assert.AreEqual(Refusal.None, a.Retrieve(Breno, "espada_ferro+2", 1)); Assert.AreEqual(1, a.State.Count("espada_ferro+2"));
        Assert.AreEqual(Refusal.None, a.Retrieve(Breno, "basalto", 3)); Assert.AreEqual(4, a.State.Stored.Single().count);
    }

    [Test]
    public void ReceitasNovasNaoDaoLucroNaVenda()
    {
        foreach (Recipe r in Tables.Crafting.recipes)
        {
            float cost = r.gold + r.needs.Sum(n => Tables.Items[n.item].price * 0.5f * n.count), back = Tables.Items[r.item].kind == ItemKind.Ammo ? 0f : Tables.Items[r.item].price * 0.5f * r.count;
            Assert.GreaterOrEqual(cost, back, r.id);
        }
    }
}
