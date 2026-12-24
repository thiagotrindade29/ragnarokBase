using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>Habilidades de monstros: dados, escolha, magia de area, veneno e furia.</summary>
public class MobSkillRulesTests
{
    private class Always : IDice { private readonly float value; public Always(float v) => value = v; public float Roll() => value; }
    private static MonsterData Boss => CombatData.Load().Monster("mob_ramalto");
    private static Stats Body(int hp = 200, int attack = 40, int defense = 10) => new Stats { maxHp = hp, attack = attack, defense = defense, accuracy = 20, evasion = 500, interval = 1f, range = 1.4f, regen = 0.1f };

    [Test]
    public void DadosDeTodasAsHabilidadesSaoValidos()
    {
        MobSkill[] all = CombatData.Load().monsters.Where(m => m.skills != null).SelectMany(m => m.skills).ToArray();
        CollectionAssert.AreEqual(new[] { "raizes", "esporos", "furia", "martelo", "sobrecarga", "chamado" }, all.Select(s => s.id));
        foreach (MobSkill s in all)
        {
            Assert.GreaterOrEqual(s.cast, 1f, s.id + " precisa de aviso");
            Assert.IsTrue(s.hpBelow > 0f || s.chance > 0f, s.id + " nunca sairia");
            Assert.IsTrue(s.power > 0f || s.poison > 0f || s.haste > 0f || s.pull > 0f || s.count > 0, s.id + " nao faz nada");
            if (s.poison > 0f || s.haste > 0f || s.harden > 0f) Assert.Greater(s.seconds, 0f, s.id);
            if (s.poison > 0f) Assert.Greater(s.every, 0f, s.id);
            MobSkillArt art = SkillArt.Current.Mob(s.id);
            Assert.IsNotNull(art.icon, s.id);
            foreach (var frames in new[] { art.warning, art.back, art.front }) Assert.IsTrue(frames.Length == 8 && frames.All(f => f != null), s.id);
            if (s.count > 0) Assert.IsNotNull(CombatData.Load().Monster(s.summon), s.id);
            if (s.Area && !s.Line) Assert.GreaterOrEqual(art.warning[0].rect.width, s.radius * 64f, s.id + ": o desenho tem que cobrir a area da regra");
        }
    }

    [Test]
    public void SorteiaDeTemposEmTemposERespeitaRecargaEAlcance()
    {
        var book = new MobSkillBook(Boss.skills, new Always(0f));
        Assert.IsNull(book.Choose(1f, 1f, 1f), "nao abre a luta com magia");
        Assert.AreEqual("raizes", book.Choose(2.1f, 1f, 1f).id);
        Assert.AreEqual("esporos", book.Choose(3f, 1f, 1f).id, "raizes em recarga");
        Assert.IsNull(book.Choose(3f, 1f, 1f), "as duas em recarga");
        book.Tick(20f);
        Assert.AreEqual("esporos", book.Choose(3f, 1f, 5f).id, "longe, so a que alcanca");
        book.Tick(20f);
        Assert.IsNull(book.Choose(3f, 1f, 9f), "longe demais para todas");
        Assert.IsNull(new MobSkillBook(Boss.skills, new Always(0.9f)).Choose(10f, 1f, 1f), "sorteio perdido");
        Assert.IsNull(new MobSkillBook(null, new Always(0f)).Choose(10f, 0.1f, 1f), "monstro sem habilidades");
    }

    [Test]
    public void FuriaSaiUmaVezPorLutaNaMetadeDaVida()
    {
        var book = new MobSkillBook(Boss.skills, new Always(0.9f));
        Assert.IsNull(book.Choose(0.1f, 0.51f, 1f));
        Assert.AreEqual("furia", book.Choose(0.1f, 0.5f, 1f).id);
        book.Tick(900f);
        Assert.IsNull(book.Choose(0.1f, 0.2f, 1f), "so uma vez");
        book.Reset();
        Assert.AreEqual("furia", book.Choose(0.1f, 0.2f, 1f).id, "luta nova");

        var f = new Fighter(Body());
        f.Apply(new Effect(Boss.skills.First(s => s.haste > 0f)));
        f.TryBegin();
        f.Tick(0.8f);
        Assert.IsFalse(f.Ready);
        f.Tick(0.04f);
        Assert.IsTrue(f.Ready, "20% mais golpes por segundo");
        f.Cleanse();
        Assert.AreEqual(0, f.Effects.Count);
    }

    [Test]
    public void MagiaNaoErraMasDefesaEGuardaValem()
    {
        var caster = new Fighter(Body());
        var target = new Fighter(Body());
        Assert.IsTrue(caster.Blast(target, new Always(0.5f), 1.5f).Landed, "mesmo contra muita esquiva");
        Assert.AreEqual(150, target.Hp, "40 x 1,5 - 10");
        target.Apply(new Effect("guarda", new SkillRank { guard = 0.5f, seconds = 5f }));
        caster.Blast(target, new Always(0.5f), 1.5f);
        Assert.AreEqual(125, target.Hp, "metade pela guarda");
        Assert.IsTrue(Ground.Inside(2.5f, 0f, 2.6f));
        Assert.IsFalse(Ground.Inside(0f, 2.5f, 2.6f), "a area e achatada como o desenho");
    }

    [Test]
    public void VenenoTiraVidaAosPoucosENuncaDerruba()
    {
        MobSkill spores = Boss.skills.First(s => s.poison > 0f);
        var f = new Fighter(Body());
        var lost = new List<int>();
        f.Bled += lost.Add;
        f.Apply(new Effect(spores));
        for (int i = 0; i < 100; i++) f.Tick(0.1f);
        CollectionAssert.AreEqual(new[] { 8, 8, 8, 8 }, lost, "4% a cada 2 s por 8 s");
        Assert.AreEqual(0, f.Effects.Count);

        f = new Fighter(Body(), 5);
        f.Apply(new Effect(spores));
        f.Tick(2f); f.Tick(2f);
        Assert.AreEqual(1, f.Hp);
        Assert.IsFalse(f.Dead);
    }
}
