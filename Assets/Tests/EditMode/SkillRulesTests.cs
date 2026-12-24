using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;

/// <summary>Energia, aprendizado, efeitos e gravacao das habilidades, sem cena.</summary>
public class SkillRulesTests
{
    private class Always : IDice { private readonly float v; public Always(float value) => v = value; public float Roll() => v; }

    private GameTables tables;
    private SkillDef[] all;

    [SetUp]
    public void Prepare() { GameData d = GameData.Load(); tables = d.Tables; all = d.Skills; }

    private LocalAuthority New(int level, CharacterSave save = null) { save ??= new CharacterSave { classId = "guerreiro" }; save.level = save.classLevel = level; return new LocalAuthority(tables, save, () => new Always(0.5f)); }
    private static Stats Body(int hp = 100, int attack = 20, int defense = 5, int energy = 40) => new Stats { maxHp = hp, attack = attack, defense = defense, accuracy = 100, interval = 0.9f, range = 1.2f, maxEnergy = energy, energyRegen = 1f };

    [Test]
    public void DadosEstaoCompletosECoerentes()
    {
        CollectionAssert.AreEquivalent(all.Select(s => s.id), tables.Classes.Values.SelectMany(c => c.skills), "cada habilidade e de uma classe so");
        CollectionAssert.AreEqual(new[] { "talho", "giro", "guarda", "brado" }, tables.Classes["guerreiro"].skills.Take(4), "as teclas 1 a 4 de quem ja jogava");
        foreach (ClassDef c in tables.Classes.Values) Assert.LessOrEqual(c.skills.Concat(tables.Classes.TryGetValue(c.from ?? "", out ClassDef first) ? first.skills : new string[0]).Count(id => tables.Skills[id].Active), 8, c.id + ": cabem todas na barra");
        int points = tables.Classes["guerreiro"].SkillPointsAt(tables.Classes["guerreiro"].growth.maxLevel);
        Assert.Greater(tables.Classes["guerreiro"].skills.Select(id => tables.Skills[id]).Where(s => !s.Gift).Sum(s => s.ranks.Length), points, "nao da para ter tudo: ha escolha");
        foreach (SkillDef s in all)
        {
            Assert.IsNotEmpty(s.name); Assert.IsNotEmpty(s.text);
            CollectionAssert.Contains(SkillUse.All, s.use);
            if (!string.IsNullOrEmpty(s.needs)) { Assert.IsTrue(tables.Skills.ContainsKey(s.needs)); Assert.That(s.needsRank, Is.InRange(1, tables.Skills[s.needs].ranks.Length)); }
            if (s.use == SkillUse.Spin || s.use == SkillUse.Shout) Assert.Greater(s.radius, 0f);
            for (int i = 0; i < s.ranks.Length; i++)
            {
                SkillRank r = s.ranks[i];
                if (s.Active) { Assert.Greater(r.energy, 0, s.id); Assert.Greater(r.cooldown, 0f, s.id); }
                if (s.use == SkillUse.Stance && r.haste <= 0f) Assert.Less(r.seconds, r.cooldown, "defesa nunca e permanente"); // o Foco dura mais que a recarga: quem o mantem paga em energia
                if (i == 0) continue;
                SkillRank p = s.ranks[i - 1];
                Assert.Greater(Worth(r), Worth(p), s.id + " melhora a cada grau");
            }
        }
        SkillArt art = SkillArt.Current;
        CollectionAssert.AreEqual(all.Select(s => s.id), art.ids);
        Assert.IsTrue(new[] { art.icons, art.slash, art.spin, art.ward, art.shout }.All(a => a.Length > 0 && a.All(s => s != null)));
    }

    private static float Worth(SkillRank r) => r.power + r.guard + r.weaken + r.regen + r.attack + r.pulse + r.rest + r.heal + r.sunder + r.ward + r.aim + r.haste + r.range + r.accuracy + (r.attributes?.Sum(a => a.value) ?? 0);

    [Test]
    public void AprenderExigeNivelPontoEHabilidadeAnterior()
    {
        LocalAuthority a = New(1);
        Assert.AreEqual(0, a.State.SkillPoints);
        Assert.AreEqual(Refusal.LevelTooLow, a.Learn("talho"));
        Assert.AreEqual(Refusal.UnknownSkill, a.Learn("nao_existe"));
        Assert.AreEqual(Refusal.UnknownSkill, a.Learn(null));
        a = New(4);
        Assert.AreEqual(3, a.State.SkillPoints);
        Assert.AreEqual(Refusal.NeedsSkill, a.Learn("giro"));
        Assert.AreEqual(Refusal.None, a.Learn("talho"));
        Assert.AreEqual(Refusal.NeedsSkill, a.Learn("giro"));
        Assert.AreEqual(Refusal.None, a.Learn("talho"));
        Assert.AreEqual(Refusal.None, a.Learn("giro"));
        Assert.AreEqual(0, a.State.SkillPoints);
        Assert.AreEqual(Refusal.NoSkillPoints, a.Learn("talho"));
        a = New(20);
        for (int i = 0; i < tables.Skills["talho"].ranks.Length; i++) Assert.AreEqual(Refusal.None, a.Learn("talho"));
        Assert.AreEqual(Refusal.SkillAtMax, a.Learn("talho"));
    }

    [Test]
    public void GuardaExigeEscudoEPassivaNaoSeUsa()
    {
        LocalAuthority a = New(6, new CharacterSave { classId = "guerreiro", items = { new Stack { item = "broquel", count = 1 } }, weapon = "espada_ferro" });
        SkillDef guard = tables.Skills["guarda"];
        Assert.AreEqual(Refusal.SkillNotLearned, a.State.CanUse(guard));
        a.Learn("guarda");
        Assert.AreEqual(Refusal.NeedsShield, a.State.CanUse(guard));
        Assert.AreEqual(Refusal.None, a.Wear("broquel"));
        Assert.AreEqual(Refusal.None, a.State.CanUse(guard));
        a.Learn("folego");
        Assert.AreEqual(Refusal.NotUsable, a.State.CanUse(tables.Skills["folego"]));
    }

    [Test]
    public void PassivaAumentaARecuperacao()
    {
        LocalAuthority a = New(5);
        Stats before = a.State.Stats;
        float life = before.regen, energy = before.energyRegen;
        a.Learn("folego");
        SkillRank r = tables.Skills["folego"].ranks[0];
        Assert.AreEqual(life + r.regen, a.State.Stats.regen, 1e-5f);
        Assert.AreEqual(energy + r.energyRegen, a.State.Stats.energyRegen, 1e-5f);
    }

    [Test]
    public void UsarGastaEnergiaRecarregaEOcupaUmGolpe()
    {
        SkillDef s = tables.Skills["talho"];
        SkillRank r = s.ranks[0];
        var f = new Fighter(Body());
        Assert.IsTrue(f.TryCast(s, r));
        Assert.AreEqual(40 - r.energy, f.Energy, 1e-4f);
        Assert.IsFalse(f.TryBegin(), "ocupa a vez do golpe comum");
        f.Tick(1f);
        Assert.AreEqual(Refusal.SkillResting, f.CanCast(s.id, r));
        Assert.IsFalse(f.TryCast(s, r));
        Assert.IsTrue(f.TryBegin(), "golpes comuns continuam durante a recarga");
        f.Tick(r.cooldown);
        Assert.IsTrue(f.TryCast(s, r));
        var tired = new Fighter(Body(), -1, r.energy - 1);
        Assert.AreEqual(Refusal.NoEnergy, tired.CanCast(s.id, r));
        Assert.IsFalse(tired.TryCast(s, r));
        tired.Tick(1f);
        Assert.IsTrue(tired.TryCast(s, r), "a energia volta com o tempo, mesmo em combate");
        tired.Tick(999f);
        Assert.AreEqual(40f, tired.Energy, 1e-4f, "nunca passa do maximo");
    }

    [Test]
    public void PotenciaMultiplicaOAtaqueAntesDaDefesa()
    {
        Stats a = Body(), b = Body();
        Assert.AreEqual(15, CombatRules.Damage(a, b, false, 0.5f));
        Assert.AreEqual(25, CombatRules.Damage(a, b, false, 0.5f, 1.5f));
        Assert.AreEqual(1, CombatRules.Damage(a, Body(defense: 999), false, 0.5f, 2f));
        Assert.AreEqual(1, CombatRules.Damage(a, b, false, 0.5f, 1f, 0f));
    }

    [Test]
    public void GuardaEBradoReduzemODanoESeSomamSemAnular()
    {
        var dice = new Always(0.5f);
        SkillRank g = tables.Skills["guarda"].ranks[4], s = tables.Skills["brado"].ranks[2];
        var mob = new Fighter(Body(attack: 105));
        int Blow(Fighter hero) => mob.Strike(hero, dice).Damage;
        Assert.AreEqual(100, Blow(new Fighter(Body(1000))));
        var hero = new Fighter(Body(1000));
        hero.Apply(new Effect("guarda", g));
        Assert.AreEqual(Mathf.RoundToInt(100 * (1 - g.guard)), Blow(hero));
        mob.Apply(new Effect("brado", s));
        Assert.AreEqual(100 * (1 - g.guard) * (1 - s.weaken), Blow(hero), 1f);
        hero.Apply(new Effect("guarda", g));
        Assert.AreEqual(1, hero.Effects.Count, "repetir recomeca, nao acumula");
        hero.Tick(g.seconds + 0.01f);
        Assert.AreEqual(0, hero.Effects.Count);
        hero.Apply(new Effect("guarda", g));
        hero.End("guarda");
        Assert.AreEqual(0, hero.Effects.Count);
    }

    // ---------- gravacao
    [Test]
    public void GravarELerGuardaHabilidadesEEnergia()
    {
        LocalAuthority a = New(6);
        foreach (string id in new[] { "talho", "talho", "giro", "guarda", "brado" }) Assert.AreEqual(Refusal.None, a.Learn(id), id);
        string json = JsonUtility.ToJson(a.Snapshot(50, 12.5f));
        CharacterSave s = GameData.Load().ParseSave(SaveFile.Version, json);
        Assert.AreEqual(12.5f, s.energy);
        var b = new LocalAuthority(tables, s, () => new Always(0f));
        foreach (SkillDef d in all) Assert.AreEqual(a.State.Skills.RankOf(d.id), b.State.Skills.RankOf(d.id), d.id);
        Assert.AreEqual(0, b.State.SkillPoints);
    }

    [Test]
    public void ArquivoDeAntesDasHabilidadesRecebeOsPontosEEnergiaCheia()
    {
        const string old = "{\"classId\":\"guerreiro\",\"level\":7,\"exp\":10,\"gold\":300,\"hp\":90,\"weapon\":\"espada_ferro\",\"items\":[],\"attributes\":{\"maxHp\":200}}";
        CharacterSave s = GameData.Load().ParseSave(2, old);
        Assert.AreEqual(-1f, s.energy);
        var a = new LocalAuthority(tables, s, () => new Always(0f));
        Assert.AreEqual(6, a.State.SkillPoints);
        Assert.AreEqual(300, a.State.Gold);
        Assert.AreEqual(a.State.Stats.maxEnergy, new Fighter(a.State.Stats, s.hp, s.energy).Energy);
        Assert.AreEqual("guerreiro", a.State.Class.id, "quem ja jogava continua Guerreiro");
    }

    [Test]
    public void GravacaoImpossivelDevolveOsPontos()
    {
        var s = new CharacterSave { classId = "guerreiro", skills = new List<AttributeValue> { new AttributeValue { id = "giro", value = 3 }, new AttributeValue { id = "talho", value = 99 }, new AttributeValue { id = "sumiu", value = 2 }, new AttributeValue { id = "brado", value = -4 }, null } };
        LocalAuthority a = New(4, s);
        Assert.AreEqual(3, a.State.Skills.RankOf("talho"), "so ate onde os pontos alcancam");
        Assert.AreEqual(0, a.State.Skills.RankOf("giro"));
        Assert.AreEqual(0, a.State.Skills.RankOf("brado"));
        Assert.AreEqual(0, a.State.SkillPoints);
        Assert.DoesNotThrow(() => New(4, new CharacterSave { classId = "guerreiro", skills = null }));
    }
}
