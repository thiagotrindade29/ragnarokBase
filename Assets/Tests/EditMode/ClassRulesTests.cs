using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;

/// <summary>Aprendiz, nivel de classe, promocao, favores, gravacao antiga e as regras novas de combate, sem cena.</summary>
public class ClassRulesTests
{
    private class Always : IDice { private readonly float v; public Always(float value) => v = value; public float Roll() => v; }
    private const string Ulric = "Instrutor Ulric", Iara = "Iara";

    private GameData data;
    private GameTables tables;

    [SetUp]
    public void Prepare() { data = GameData.Load(); tables = data.Tables; }

    private LocalAuthority Load(CharacterSave s) => new LocalAuthority(tables, s, () => new Always(0.99f));
    private LocalAuthority Novice(int classLevel = 1, int level = 1) { CharacterSave s = data.NewCharacter(); s.level = level; s.classLevel = classLevel; return Load(s); }
    private static Stats Body(int hp = 100, int attack = 20, int defense = 5) => new Stats { maxHp = hp, attack = attack, defense = defense, accuracy = 100, interval = 1f, range = 1.2f, maxEnergy = 40, energyRegen = 1f };

    [Test]
    public void PersonagemNovoComecaAprendizENivelDeClasseAndaSozinho()
    {
        LocalAuthority a = Novice();
        Assert.AreEqual("aprendiz", a.State.Class.id);
        Assert.AreEqual(0, a.State.SkillPoints);
        for (int i = 0; i < 400 && !a.State.AtMaxClassLevel; i++) a.Defeat("mob_brotolho");
        Assert.AreEqual(10, a.State.ClassLevel);
        Assert.AreEqual(9, a.State.SkillPoints);
        Assert.That(a.State.Level, Is.InRange(4, 6), "a promocao chega por volta do nivel 5");
        int level = a.State.Level, exp = a.State.Exp;
        Assert.AreEqual(0, a.Defeat("mob_brotolho").classLevels);
        Assert.AreEqual(0, a.State.ClassExp, "no maximo, a experiencia de classe para");
        Assert.IsTrue(a.State.Level > level || a.State.Exp > exp, "a do personagem continua");
    }

    [Test]
    public void OsNovePontosDoAprendizCompramTudo()
    {
        LocalAuthority a = Novice(10, 5);
        foreach (string id in new[] { "nocoes", "nocoes", "nocoes", "nocoes", "nocoes", "curativo", "curativo", "curativo", "corpo_mole" }) Assert.AreEqual(Refusal.None, a.Learn(id), id);
        Assert.AreEqual(0, a.State.SkillPoints);
        Assert.IsTrue(a.State.Skills.All.All(s => a.State.Skills.RankOf(s.id) == s.ranks.Length));
        Assert.AreEqual(Refusal.UnknownSkill, a.Learn("talho"), "a arvore do Guerreiro ainda esta fechada");
        Assert.AreEqual(2.5f, a.State.Stats.rest);
    }

    [Test]
    public void ClasseDaBonusDeAtributoENaoDuplicaAoCarregar()
    {
        int With(int classLevel) => Novice(classLevel, 5).State.Attributes.Sum(x => x.Mastery);
        Assert.AreEqual(0, With(1));
        Assert.AreEqual(5, With(10));
        LocalAuthority a = Novice(10, 5);
        LocalAuthority b = Load(data.ParseSave(SaveFile.Version, JsonUtility.ToJson(a.Snapshot(50))));
        Assert.AreEqual(JsonUtility.ToJson(a.State.Stats), JsonUtility.ToJson(b.State.Stats));
    }

    [Test]
    public void PromocaoExigeNivelEInstrutorEMantemTudo()
    {
        LocalAuthority early = Novice(9, 5);
        Assert.AreEqual(Refusal.ClassLevelTooLow, early.Promote(Ulric, "guerreiro"));
        CharacterSave s = data.NewCharacter();
        s.level = 5; s.classLevel = 10; s.exp = 33; s.gold = 321; s.weapon = "espada_ferro"; s.shield = "broquel"; s.boots = "botas_trilha";
        LocalAuthority a = Load(s);
        a.Raise("forca"); a.Learn("nocoes"); a.Learn("curativo");
        Assert.AreEqual(Refusal.PointsLeft, a.Promote(Ulric, "guerreiro"), "faltam pontos para gastar");
        Assert.AreEqual(Refusal.None, a.Learn("nocoes", "nocoes", "nocoes", "nocoes", "curativo", "curativo", "corpo_mole"));
        Assert.AreEqual(Refusal.ShopRefuses, a.Promote(Iara, "guerreiro"));
        Assert.AreNotEqual(Refusal.None, a.Promote(Ulric, "aprendiz"));
        Assert.AreNotEqual(Refusal.None, a.Promote(Ulric, null));
        int points = a.State.Points;
        Stats before = a.State.Stats;
        Assert.AreEqual(Refusal.None, a.Promote(Ulric, "guerreiro"));
        ICharacterView w = a.State;
        Assert.AreEqual("guerreiro", w.Class.id);
        Assert.AreEqual((1, 0, 5, 33, 321), (w.ClassLevel, w.ClassExp, w.Level, w.Exp, w.Gold));
        Assert.AreEqual(points, w.Points);
        Assert.AreEqual("espada_ferro", w.Worn(ItemKind.Weapon).id);
        Assert.AreEqual("broquel", w.Worn(ItemKind.Shield).id);
        Assert.AreEqual(5, w.Skills.RankOf("nocoes"));
        Assert.AreEqual(3, w.Skills.RankOf("curativo"));
        Assert.AreEqual(0, w.SkillPoints);
        CollectionAssert.AreEqual(new[] { "curativo", "corpo_mole", "", "", "", "", "", "" }, w.Bar, "os atalhos continuam nas mesmas teclas");
        Assert.AreEqual(Refusal.WrongClass, a.Promote(Ulric, "guerreiro"), "so uma vez");
        Assert.Greater(w.Stats.maxHp, before.maxHp);
        Assert.Greater(w.Stats.attack, before.attack - 1);
        LocalAuthority b = Load(data.ParseSave(SaveFile.Version, JsonUtility.ToJson(a.Snapshot(50))));
        Assert.AreEqual((w.Class.id, w.ClassLevel, w.SkillPoints, 5), (b.State.Class.id, b.State.ClassLevel, b.State.SkillPoints, b.State.Skills.RankOf("nocoes")));
    }

    [Test]
    public void RascunhoValeInteiroOuNaoVale()
    {
        CharacterSave s = data.NewCharacter();
        s.classId = "guerreiro"; s.level = s.classLevel = 6;
        LocalAuthority a = Load(s);
        Assert.AreEqual(5, a.State.SkillPoints);
        Assert.AreEqual(Refusal.NeedsSkill, a.Learn("talho", "giro"));
        Assert.AreEqual(0, a.State.Skills.RankOf("talho"), "nada foi gasto");
        Assert.AreEqual(Refusal.NoSkillPoints, a.State.CanLearn("talho", "talho", "talho", "talho", "talho", "talho"));
        Assert.AreEqual(Refusal.None, a.State.CanLearn());
        Assert.AreEqual(Refusal.None, a.Learn("talho", "talho", "giro"));
        Assert.AreEqual((2, 1, 2), (a.State.Skills.RankOf("talho"), a.State.Skills.RankOf("giro"), a.State.SkillPoints));
    }

    [Test]
    public void AtalhosTrocamDeLugarEFicamGravados()
    {
        CharacterSave s = data.NewCharacter();
        s.classId = "guerreiro"; s.level = s.classLevel = 6;
        LocalAuthority a = Load(s);
        a.Learn("talho", "talho", "giro", "pericia");
        CollectionAssert.AreEqual(new[] { "talho", "giro", "", "", "", "", "", "" }, a.State.Bar, "a passiva nao entra na barra");
        Assert.AreEqual(Refusal.None, a.Arrange(7, "talho"));
        Assert.AreEqual(Refusal.None, a.Arrange(1, "talho"), "troca com o giro");
        CollectionAssert.AreEqual(new[] { "", "talho", "", "", "", "", "", "giro" }, a.State.Bar);
        Assert.AreEqual(Refusal.SkillNotLearned, a.Arrange(0, "brado"));
        Assert.AreEqual(Refusal.NotUsable, a.Arrange(0, "pericia"));
        Assert.AreEqual(Refusal.UnknownSkill, a.Arrange(0, "nao_existe"));
        Assert.AreEqual(Refusal.NotUsable, a.Arrange(8, "talho"));
        a.Arrange(7, null);
        LocalAuthority b = Load(data.ParseSave(SaveFile.Version, JsonUtility.ToJson(a.Snapshot(50))));
        CollectionAssert.AreEqual(new[] { "", "talho", "", "", "", "", "", "" }, b.State.Bar);
        // arquivo de antes dos atalhos: cada habilidade na tecla de sempre
        CharacterSave old = a.Snapshot(50); old.bar = null;
        CollectionAssert.AreEqual(new[] { "talho", "giro", "", "", "", "", "", "" }, Load(old).State.Bar);
    }

    [Test]
    public void GuerreiroUsaTudoOQueOAprendizUsa() => CollectionAssert.IsSubsetOf(tables.Classes["aprendiz"].gear, tables.Classes["guerreiro"].gear);

    [Test]
    public void GravacaoDaVersao2ContinuaGuerreiroSemPerderNada()
    {
        const string old = "{\"classId\":\"guerreiro\",\"level\":9,\"exp\":1268,\"gold\":244,\"hp\":150,\"energy\":20,\"weapon\":\"espada_ferro\",\"shield\":\"broquel\",\"boots\":\"botas_trilha\"," +
            "\"grades\":[{\"id\":\"weapon\",\"value\":3},{\"id\":\"shield\",\"value\":1}],\"spent\":[{\"id\":\"forca\",\"value\":8},{\"id\":\"vigor\",\"value\":6}]," +
            "\"skills\":[{\"id\":\"talho\",\"value\":3},{\"id\":\"guarda\",\"value\":2},{\"id\":\"giro\",\"value\":1},{\"id\":\"brado\",\"value\":1}],\"items\":[{\"item\":\"pocao\",\"count\":4}]}";
        string dir = Path.Combine(Path.GetTempPath(), "ardelume_v2_" + System.Guid.NewGuid().ToString("N")), path = Path.Combine(dir, "progresso.sav");
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(path, $"SOLVERDE 2 {SaveFile.Checksum(old):x8}\n{old}");
            Assert.AreEqual(LoadOutcome.Loaded, new SaveFile(path).Read(data.ParseSave, out CharacterSave s));
            Assert.IsTrue(File.Exists(path + ".v2"), "o arquivo antigo ganha uma copia permanente");
            ICharacterView w = Load(s).State;
            Assert.AreEqual(("guerreiro", 9, 1268, 244), (w.Class.id, w.Level, w.Exp, w.Gold));
            Assert.AreEqual((9, 1), (w.ClassLevel, w.SkillPoints), "os mesmos 8 pontos de antes");
            Assert.AreEqual((3, 2, 1, 1), (w.Skills.RankOf("talho"), w.Skills.RankOf("guarda"), w.Skills.RankOf("giro"), w.Skills.RankOf("brado")));
            Assert.IsTrue(tables.Classes["aprendiz"].skills.All(id => w.Skills.RankOf(id) == tables.Skills[id].ranks.Length), "ja sabe tudo de Aprendiz");
            Assert.AreEqual(3, w.Worn(ItemKind.Weapon).Grade);
            Assert.AreEqual(4, w.Count("pocao"));
        }
        finally { Directory.Delete(dir, true); }
        ICharacterView top = Load(data.ParseSave(2, "{\"level\":20}")).State;
        Assert.AreEqual(("guerreiro", 20, 19), (top.Class.id, top.ClassLevel, top.SkillPoints));
    }

    [Test]
    public void FavorEnsinaSemGastarPontoEUmaVezSo()
    {
        SkillDef march = tables.Skills["marcha"];
        LocalAuthority a = Load(new CharacterSave { classId = "guerreiro", items = { new Stack { item = "musgo", count = 6 }, new Stack { item = "folha", count = 7 } } });
        Assert.AreEqual(Refusal.NeedsFavor, a.Learn("marcha"));
        Assert.AreEqual(Refusal.NoMaterial, a.DoFavor(Iara, "marcha"));
        Assert.AreEqual(7, a.State.Count("folha"), "nada foi tirado");
        a = Load(new CharacterSave { classId = "guerreiro", items = { new Stack { item = "musgo", count = 6 }, new Stack { item = "folha", count = 9 } } });
        Assert.AreEqual(Refusal.ShopRefuses, a.DoFavor(Ulric, "marcha"));
        Assert.AreEqual(Refusal.UnknownSkill, a.DoFavor(Iara, "talho"));
        Assert.AreEqual(Refusal.None, a.DoFavor(Iara, "marcha"));
        Assert.AreEqual((0, 1, 0), (a.State.Count("musgo"), a.State.Count("folha"), a.State.SkillPoints));
        Assert.AreEqual(march.ranks[0].stride, a.State.Stats.stride);
        Assert.AreEqual(Refusal.SkillAtMax, a.DoFavor(Iara, "marcha"));
        Assert.AreEqual(1, Load(data.ParseSave(SaveFile.Version, JsonUtility.ToJson(a.Snapshot(50)))).State.Skills.RankOf("marcha"));
        Assert.AreEqual(Refusal.WrongClass, Novice().DoFavor(Iara, "marcha"));
    }

    // ---------- combate
    [Test]
    public void PericiaSoValeComEspada()
    {
        LocalAuthority a = Load(new CharacterSave { classId = "guerreiro", level = 3, classLevel = 3, weapon = "espada_ferro" });
        int before = a.State.Stats.attack, sword = tables.Items["espada_ferro"].attack;
        a.Learn("pericia");
        Assert.AreEqual(before + 2, a.State.Stats.attack);
        a.TakeOff(ItemKind.Weapon);
        Assert.AreEqual(before - sword, a.State.Stats.attack);
    }

    [Test]
    public void PulsoCuraParadoNaLutaEAndandoSoComMarcha()
    {
        Stats s = Body(200); s.pulse = 20;
        var foe = new Fighter(Body());
        int Won(float stride, bool walking)
        {
            s.stride = stride;
            var f = new Fighter(s, 100) { Walking = walking };
            int won = 0; f.Pulsed += n => won += n;
            foe.Strike(f, new Always(0.5f)); // em combate
            int hp = f.Hp;
            for (float t = 0f; t < CombatRules.PulseSeconds + 0.05f; t += 0.1f) f.Tick(0.1f);
            Assert.AreEqual(hp + won, f.Hp);
            return won;
        }
        Assert.AreEqual(20, Won(0f, false));
        Assert.AreEqual(0, Won(0f, true));
        Assert.AreEqual(15, Won(0.75f, true));
    }

    [Test]
    public void SentadoDescansaMaisRapido()
    {
        Stats s = Body(1000); s.regen = 0.03f; s.rest = 2f;
        Fighter up = new Fighter(s, 100, 0f), down = new Fighter(s, 100, 0f) { Seated = true };
        up.Tick(5f); down.Tick(5f);
        Assert.AreEqual((up.Hp - 100) * 2, down.Hp - 100, 2);
        Assert.AreEqual(up.Energy * 2f, down.Energy, 0.01f);
    }

    [Test]
    public void TalhoAtordoaMasNaoOChefe()
    {
        SkillDef cut = tables.Skills["talho"];
        SkillRank top = cut.ranks[9];
        Fighter hero = new Fighter(Body()), mob = new Fighter(Body(5000)), boss = new Fighter(Body(5000)) { Boss = true };
        var dice = new Always(0.2f); // acerta, sem critico, e passa na chance de atordoar
        hero.Strike(mob, dice, cut, top); hero.Strike(boss, dice, cut, top);
        Assert.IsTrue(mob.Stunned); Assert.IsFalse(boss.Stunned);
        Assert.IsFalse(mob.TryBegin(), "atordoado nao bate");
        mob.Tick(top.stunSeconds + 0.01f);
        Assert.IsFalse(mob.Stunned);
        hero.Strike(mob, dice, cut, cut.ranks[4]);
        Assert.IsFalse(mob.Stunned, "so do grau 6 em diante");
    }

    [Test]
    public void AfrontaTiraDefesaEDaAtaque()
    {
        SkillRank r = tables.Skills["afronta"].ranks[4];
        var dice = new Always(0.5f);
        Fighter hero = new Fighter(Body(5000, 100, 0)), mob = new Fighter(Body(5000, 100, 40));
        Assert.AreEqual(60, hero.Strike(mob, dice).Damage);
        Assert.AreEqual(100, mob.Strike(hero, dice).Damage);
        mob.Apply(new Effect("afronta", r));
        Assert.AreEqual(Mathf.RoundToInt(100 - 40 * (1 - r.sunder)), hero.Strike(mob, dice).Damage);
        Assert.AreEqual(Mathf.RoundToInt(100 * (1 + r.rage)), mob.Strike(hero, dice).Damage);
    }

    [Test]
    public void FibraCortaMagiaEAcabaDepoisDosGolpes()
    {
        SkillRank r = tables.Skills["fibra"].ranks[4];
        var dice = new Always(0.5f);
        Fighter hero = new Fighter(Body(5000, 10, 0)), mob = new Fighter(Body(5000, 100));
        hero.Apply(new Effect("fibra", r));
        Assert.IsTrue(hero.Steady);
        Assert.AreEqual(100, mob.Strike(hero, dice).Damage, "golpe comum entra inteiro");
        Assert.AreEqual(Mathf.RoundToInt(100 * (1 - r.ward)), mob.Blast(hero, dice, 1f).Damage);
        for (int i = 2; i < r.hits; i++) { Assert.IsTrue(hero.Steady); mob.Strike(hero, dice); }
        Assert.IsFalse(hero.Steady);
        Assert.AreEqual(100, mob.Blast(hero, dice, 1f).Damage);
    }

    [Test]
    public void FingirDeCaidoFazOMonstroVoltarMenosODetector()
    {
        var f = new Fighter(Body());
        f.Apply(new Effect("corpo_mole", 12f, true));
        Assert.IsTrue(f.Hidden); Assert.IsTrue(f.Ready, "fingir nao atordoa");
        foreach (bool seer in new[] { false, true })
        {
            var mind = new MonsterMind(MonsterTraits.Aggressive | (seer ? MonsterTraits.Detector : 0), 5f, 9f, new Always(0.5f));
            mind.Provoke();
            Assert.AreEqual(seer ? MonsterState.Attack : MonsterState.Return, mind.Decide(0.1f, new Senses { distance = 1f, range = 1.2f, fromHome = 3f, alive = true, hidden = f.Hidden }));
        }
    }
}
