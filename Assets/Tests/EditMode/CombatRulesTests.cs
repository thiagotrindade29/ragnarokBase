using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>Regras de combate sem cena, sem quadros e sem Unity: o mesmo codigo que um servidor usaria.</summary>
public class CombatRulesTests
{
    private class Fixed : IDice
    {
        private readonly Queue<float> rolls;
        public Fixed(params float[] values) => rolls = new Queue<float>(values);
        public float Roll() => rolls.Dequeue();
    }

    private static Stats Basic(int hp = 100, int attack = 20, int defense = 5) => new Stats { maxHp = hp, attack = attack, defense = defense, accuracy = 10, evasion = 10, critical = 0.1f, interval = 1f, range = 1f, regen = 0.1f };

    [Test]
    public void RegrasNaoDependemDaUnity() => Assert.IsFalse(typeof(Fighter).Assembly.GetReferencedAssemblies().Any(a => a.Name.StartsWith("Unity")));

    [Test]
    public void GolpeNormalDescontaDefesa()
    {
        var target = new Fighter(Basic());
        HitResult hit = new Fighter(Basic()).Strike(target, new Fixed(0.5f, 0.5f, 0.5f)); // sem critico, acerta, dano medio
        Assert.IsTrue(hit.Landed);
        Assert.IsFalse(hit.Critical);
        Assert.AreEqual(15, hit.Damage);
        Assert.AreEqual(85, target.Hp);
    }

    [Test]
    public void CriticoIgnoraDefesaENaoErra()
    {
        HitResult hit = new Fighter(Basic()).Strike(new Fighter(Basic()), new Fixed(0.05f, 0.5f));
        Assert.IsTrue(hit.Critical);
        Assert.AreEqual(30, hit.Damage);
    }

    [Test]
    public void ErroNaoTiraVida()
    {
        var target = new Fighter(Basic());
        Assert.IsFalse(new Fighter(Basic()).Strike(target, new Fixed(0.5f, 0.99f)).Landed);
        Assert.AreEqual(100, target.Hp);
    }

    [Test]
    public void DanoMinimoEUm() => Assert.AreEqual(1, CombatRules.Damage(Basic(attack: 2), Basic(defense: 50), false, 0f));

    [Test]
    public void MorteParaTudo()
    {
        var target = new Fighter(Basic(hp: 10));
        var attacker = new Fighter(Basic());
        HitResult hit = attacker.Strike(target, new Fixed(0.5f, 0.5f, 0.5f));
        Assert.IsTrue(hit.Killed && target.Dead);
        Assert.AreEqual(0, target.Hp);
        Assert.IsFalse(target.TryBegin(), "morto nao ataca");
        Assert.IsFalse(attacker.Strike(target, new Fixed()).Landed, "morto nao e golpeado");
        target.Tick(100f);
        Assert.AreEqual(0, target.Hp, "morto nao se recupera");
    }

    [Test]
    public void IntervaloEntreGolpes()
    {
        var f = new Fighter(Basic());
        Assert.IsTrue(f.TryBegin());
        Assert.IsFalse(f.TryBegin());
        f.Tick(0.5f);
        Assert.IsFalse(f.Ready);
        f.Tick(0.51f);
        Assert.IsTrue(f.TryBegin());
    }

    [Test]
    public void VidaSoVoltaForaDeCombate()
    {
        var f = new Fighter(Basic(), 50);
        f.TryBegin();
        for (int i = 0; i < 30; i++) f.Tick(0.1f);
        Assert.AreEqual(50, f.Hp);
        for (int i = 0; i < 1000; i++) f.Tick(0.1f);
        Assert.AreEqual(100, f.Hp);
    }

    [Test]
    public void MonstroPassivoSoReageProvocadoEVoltaParaCasa()
    {
        var mind = new MonsterMind(false, 5f, 9f);
        Assert.AreEqual(MonsterOrder.Idle, mind.Decide(1f, true, 1f, 0f));
        mind.Provoke();
        Assert.AreEqual(MonsterOrder.Chase, mind.Decide(3f, true, 1f, 0f));
        Assert.AreEqual(MonsterOrder.Strike, mind.Decide(0.9f, true, 1f, 0f));
        Assert.AreEqual(MonsterOrder.Return, mind.Decide(3f, true, 1f, 9.5f));
        Assert.AreEqual(MonsterOrder.Return, mind.Decide(1f, true, 1f, 4f), "segue ate chegar em casa");
        Assert.AreEqual(MonsterOrder.Idle, mind.Decide(3f, true, 1f, 0.5f));
    }

    [Test]
    public void MonstroAgressivoAtacaQuemEntraNaVisao()
    {
        var mind = new MonsterMind(true, 4f, 9f);
        Assert.AreEqual(MonsterOrder.Idle, mind.Decide(4.1f, true, 1f, 0f));
        Assert.AreEqual(MonsterOrder.Chase, mind.Decide(3.9f, true, 1f, 0f));
        Assert.AreEqual(MonsterOrder.Return, mind.Decide(1f, false, 1f, 2f), "alvo morto");
    }

    /// <summary>Equilibrio: 400 duelos por monstro com os dados reais do jogo.</summary>
    [TestCase("mob_brotolho", 0.99f, 2f, 8f)] [TestCase("mob_musgorra", 0.95f, 6f, 20f)] [TestCase("mob_espinhaco", 0.9f, 4f, 14f)]
    public void HeroiVenceDueloIndividual(string id, float minWins, float minSeconds, float maxSeconds)
    {
        CombatData data = CombatData.Load();
        GameTables tables = GameData.Load().Tables;
        int wins = 0;
        float total = 0f;
        for (int seed = 0; seed < 400; seed++)
        {
            var dice = new Dice(seed);
            Fighter hero = new Fighter(tables.Classes[tables.DefaultClass].stats), mob = new Fighter(data.Monster(id).stats);
            float t = 0f;
            for (; !hero.Dead && !mob.Dead && t < 120f; t += 0.05f)
            {
                hero.Tick(0.05f); mob.Tick(0.05f);
                if (hero.TryBegin()) hero.Strike(mob, dice);
                if (mob.TryBegin()) mob.Strike(hero, dice);
            }
            total += t;
            if (mob.Dead) wins++;
        }
        TestContext.WriteLine($"{id}: {wins / 4f}% de vitorias, {total / 400f:F1} s por duelo");
        Assert.GreaterOrEqual(wins / 400f, minWins);
        Assert.That(total / 400f, Is.InRange(minSeconds, maxSeconds));
    }
}
