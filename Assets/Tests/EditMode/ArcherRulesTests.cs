using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;

/// <summary>Regras do Arqueiro: promocao, arco, aljava, fabricacao e tiro resolvido na saida da flecha.</summary>
public class ArcherRulesTests
{
    private class Always : IDice { private readonly float v; public Always(float value) => v = value; public float Roll() => v; }
    private const string Lira = "Caçadora Lira", Dorn = "Ferreiro Dorn";
    private GameTables tables;

    [SetUp]
    public void Prepare() => tables = GameData.Load().Tables;

    private static Stack S(string item, int count) => new Stack { item = item, count = count };
    private LocalAuthority New(CharacterSave s) => new LocalAuthority(tables, s, () => new Always(0.5f));
    private LocalAuthority Archer(int level, params Stack[] items) => New(new CharacterSave { classId = "arqueiro", level = level, classLevel = level, weapon = "arco_curto", gold = 500, items = items.ToList() });
    private LocalAuthority Ready(params Stack[] items)
    {
        LocalAuthority a = New(new CharacterSave { classId = "aprendiz", level = 5, classLevel = 10, weapon = "espada_ferro", shield = "broquel", armor = "colete", items = items.ToList() });
        foreach (string id in new[] { "nocoes", "nocoes", "nocoes", "nocoes", "nocoes", "curativo", "curativo", "curativo", "corpo_mole" }) Assert.AreEqual(Refusal.None, a.Learn(id), id);
        return a;
    }

    [Test]
    public void LiraEntregaOArcoGuardaAEspadaEDevolveOsPontos()
    {
        LocalAuthority a = Ready();
        int free = a.State.Points;
        Assert.AreEqual(Refusal.None, a.Raise("forca"));
        Assert.AreNotEqual(Refusal.None, a.Promote("Instrutor Ulric", "arqueiro"), "quem ensina arco e a Lira");
        Assert.AreEqual(Refusal.None, a.Promote(Lira, "arqueiro"));
        Assert.AreEqual("arqueiro", a.State.Class.id);
        Assert.AreEqual("arco_curto", a.State.Worn(ItemKind.Weapon).id);
        Assert.IsNull(a.State.Worn(ItemKind.Shield), "arco ocupa as duas maos");
        Assert.AreEqual("colete", a.State.Worn(ItemKind.Armor).id);
        Assert.AreEqual(1, a.State.Count("espada_ferro"));
        Assert.AreEqual(1, a.State.Count("broquel"));
        Assert.AreEqual(200, a.State.Count("flecha_comum"));
        Assert.AreEqual(free, a.State.Points);
        Assert.AreEqual(5f, a.State.Stats.range);
        Assert.AreEqual(Refusal.WrongClass, a.Wear("espada_ferro"));
        Assert.AreEqual(5, a.State.Skills.RankOf("nocoes"), "o que sabia continua");
        Assert.AreNotEqual(Refusal.None, a.Promote(Lira, "arqueiro"), "uma vez so");
    }

    [Test]
    public void SemEspacoNaMochilaNadaMuda()
    {
        string[] junk = tables.Items.Values.Where(i => i.id != "espada_ferro" && i.id != "broquel" && i.kind != ItemKind.Ammo).Take(Bag.Slots).Select(i => i.id).ToArray();
        LocalAuthority a = Ready(junk.Select(i => S(i, 1)).ToArray());
        Assert.AreEqual(Refusal.BagFull, a.Promote(Lira, "arqueiro"));
        Assert.AreEqual("aprendiz", a.State.Class.id);
        Assert.AreEqual("espada_ferro", a.State.Worn(ItemKind.Weapon).id);
        Assert.AreEqual(0, a.State.Count("flecha_comum"));
    }

    [Test]
    public void FlechaSomaAtaqueGastaETrocaSozinhaQuandoAcaba()
    {
        LocalAuthority a = Archer(7, S("flecha_comum", 30), S("flecha_ferro", 2));
        Assert.AreEqual("flecha_comum", a.State.Arrow.id, "sem escolha, a mais fraca");
        int plain = a.State.Stats.attack;
        Assert.AreEqual(Refusal.None, a.Wear("flecha_ferro"));
        Assert.AreEqual(plain + 8, a.State.Stats.attack);
        Assert.AreEqual(Refusal.None, a.Shoot(2));
        Assert.AreEqual("flecha_comum", a.State.Arrow.id);
        Assert.AreEqual(plain, a.State.Stats.attack);
        Assert.AreEqual(Refusal.NoArrows, a.Shoot(31), "ou todas, ou nenhuma");
        Assert.AreEqual(30, a.State.Count("flecha_comum"));
        Assert.AreEqual(Refusal.None, a.Shoot(30));
        Assert.IsNull(a.State.Arrow);
        Assert.AreEqual(Refusal.NoArrows, a.Shoot(1));
        Assert.AreEqual(Refusal.NeedsBow, New(new CharacterSave { classId = "guerreiro", weapon = "espada_ferro" }).Shoot(1));
    }

    [Test]
    public void FlechaForteExigeNivelEAEscolhaFicaGravada()
    {
        LocalAuthority a = Archer(6, S("flecha_ferro", 5), S("flecha_espinho", 5), S("flecha_comum", 5));
        Assert.AreEqual(Refusal.LevelTooLow, a.Wear("flecha_espinho"));
        Assert.AreEqual(Refusal.None, a.Wear("flecha_ferro"));
        LocalAuthority b = New(JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(a.Snapshot(1))));
        Assert.AreEqual("flecha_ferro", b.State.Arrow.id);
        CharacterSave old = a.Snapshot(1); old.ammo = null;
        Assert.AreEqual("flecha_comum", New(old).State.Arrow.id, "arquivo de antes do arco");
        Assert.AreEqual(Refusal.None, a.TakeOff(ItemKind.Weapon));
        Assert.IsNull(a.State.Arrow, "sem arco a flecha nao conta");
        Assert.AreEqual(1.25f, a.State.Stats.range);
    }

    [Test]
    public void HabilidadesDoArcoPedemArcoEFlechas()
    {
        LocalAuthority a = Archer(10, S("flecha_comum", 2));
        foreach (string id in new[] { "disparo_duplo", "disparo_duplo", "disparo_duplo", "saraivada", "olhos_aguia", "olhos_aguia", "olhos_aguia" }) Assert.AreEqual(Refusal.None, a.Learn(id), id);
        SkillDef twin = tables.Skills["disparo_duplo"], rain = tables.Skills["saraivada"];
        Assert.AreEqual(7f, a.State.Stats.range, "5 do arco e 2 do treino");
        Assert.AreEqual(Refusal.None, a.State.CanUse(twin));
        Assert.AreEqual(Refusal.NoArrows, a.State.CanUse(rain));
        a.TakeOff(ItemKind.Weapon);
        Assert.AreEqual(Refusal.NeedsBow, a.State.CanUse(twin));
        Assert.AreEqual(1.25f, a.State.Stats.range);
    }

    [Test]
    public void PrecisaoFortaleceOArcoEForcaNao()
    {
        LocalAuthority a = Archer(5, S("flecha_comum", 9));
        int attack = a.State.Stats.attack;
        a.Raise("forca");
        Assert.AreEqual(attack, a.State.Stats.attack);
        a.Raise("precisao");
        Assert.AreEqual(attack + 1, a.State.Stats.attack);
    }

    [Test]
    public void DornFabricaELiraEnsinaAEntalhar()
    {
        LocalAuthority a = Archer(5, S("basalto", 1), S("folha", 5), S("musgo", 5));
        Recipe iron = tables.Crafting.recipes.First(r => r.item == "flecha_ferro");
        int gold = a.State.Gold;
        Assert.AreNotEqual(Refusal.None, a.Craft(Lira, iron.id), "so o Dorn tem a bancada");
        Assert.AreEqual(Refusal.None, a.Craft(Dorn, iron.id));
        Assert.AreEqual(50, a.State.Count("flecha_ferro"));
        Assert.AreEqual(gold - iron.gold, a.State.Gold);
        Assert.AreEqual(Refusal.NoMaterial, a.Craft(Dorn, iron.id));
        Assert.AreNotEqual(Refusal.None, a.Carve("entalhar"), "ainda nao aprendeu");
        SkillDef carve = tables.Skills["entalhar"];
        Assert.AreEqual(Lira, carve.favor.npc);
        var save = a.Snapshot(1);
        save.skills.Add(new AttributeValue { id = "entalhar", value = 1 });
        a = New(save);
        Assert.AreEqual(Refusal.None, a.Carve("entalhar"));
        Assert.AreEqual(30, a.State.Count("flecha_comum"));
        Assert.AreEqual(4, a.State.Count("musgo"));
    }

    [Test]
    public void ComprarFabricarEVenderFlechaNuncaDaLucro()
    {
        foreach (Item i in tables.Items.Values.Where(i => i.kind == ItemKind.Ammo)) Assert.IsFalse(tables.Shops.Values.Any(s => s.Wants(i)), i.id);
        Assert.AreEqual(999, tables.Items["flecha_comum"].Stack);
        LocalAuthority a = Archer(5, S("flecha_comum", 960));
        Assert.AreEqual(Refusal.BagFull, a.Buy("Tarin", "flecha_comum", 100));
        Assert.AreEqual(500, a.State.Gold);
    }

    [Test]
    public void TiroEResolvidoNaSaidaESoDoiNaChegada()
    {
        var bow = new Stats { maxHp = 100, attack = 30, accuracy = 50, interval = 1f, range = 5f };
        Assert.IsTrue(bow.Ranged);
        Fighter a = new Fighter(bow), b = new Fighter(new Stats { maxHp = 40, defense = 5, interval = 1f, range = 1f });
        HitResult first = a.Aim(b, new Always(0.5f)), second = a.Aim(b, new Always(0.5f));
        Assert.AreEqual(40, b.Hp);
        Assert.AreEqual(25, first.Damage);
        Assert.IsFalse(b.Take(first).Killed);
        Assert.IsTrue(b.Take(second).Killed);
        Assert.IsFalse(b.Take(second).Landed, "quem ja caiu nao sente a segunda flecha");
    }

    [Test]
    public void MonstroQueNaoAlcancaOAtiradorDesisteESoVoltaDepoisDeChegarEmCasa()
    {
        var mind = new MonsterMind(MonsterTraits.None, 5f, 9f, new Always(0.5f));
        var far = new Senses { distance = 5f, range = 1.3f, fromHome = 3f, alive = true, unreachable = true };
        mind.Provoke();
        for (float t = 0f; t < 4f; t += 0.5f) { mind.Provoke(); Assert.AreEqual(MonsterState.Chase, mind.Decide(0.5f, far)); }
        for (int i = 0; i < 4; i++) { mind.Provoke(); mind.Decide(0.5f, far); }
        Assert.AreEqual(MonsterState.Return, mind.State, "tiros nao renovam a paciencia");
        mind.Provoke();
        Assert.AreEqual(MonsterState.Return, mind.State);
        far.fromHome = 0.5f; far.unreachable = false;
        mind.Decide(0.5f, far);
        mind.Provoke();
        Assert.AreEqual(MonsterState.Chase, mind.State, "em casa, volta a reagir");
    }
}
