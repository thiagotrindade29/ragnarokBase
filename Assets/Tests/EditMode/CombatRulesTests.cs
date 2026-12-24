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

    private class Same : IDice { private readonly float value; public Same(float v) => value = v; public float Roll() => value; }
    private static Senses At(float distance, float fromHome = 0f, bool alive = true, bool hidden = false, bool unreachable = false) => new Senses { distance = distance, range = 1f, fromHome = fromHome, alive = alive, hidden = hidden, unreachable = unreachable };

    [Test]
    public void MonstroPassivoSoReageProvocadoEVoltaParaCasa()
    {
        var mind = new MonsterMind(MonsterTraits.None, 5f, 9f, new Same(0.5f));
        Assert.AreEqual(MonsterState.Idle, mind.Decide(0.1f, At(1f)));
        mind.Provoke();
        Assert.AreEqual(MonsterState.Chase, mind.Decide(0.1f, At(3f)));
        Assert.AreEqual(MonsterState.Attack, mind.Decide(0.1f, At(0.9f)));
        Assert.AreEqual(MonsterState.Return, mind.Decide(0.1f, At(3f, 9.5f)));
        Assert.AreEqual(MonsterState.Return, mind.Decide(0.1f, At(1f, 4f)), "segue ate chegar em casa");
        Assert.AreEqual(MonsterState.Idle, mind.Decide(0.1f, At(3f, 0.5f)));
    }

    [Test]
    public void MonstroAgressivoProcuraACadaMeioSegundo()
    {
        var mind = new MonsterMind(MonsterTraits.Aggressive, 4f, 9f, new Same(0.5f));
        Assert.AreEqual(MonsterState.Idle, mind.Decide(0.1f, At(4.1f)));
        Assert.AreEqual(MonsterState.Idle, mind.Decide(0.3f, At(3.9f)), "ainda nao olhou de novo");
        Assert.AreEqual(MonsterState.Chase, mind.Decide(0.3f, At(3.9f)));
        Assert.AreEqual(MonsterState.Return, mind.Decide(0.1f, At(1f, 2f, alive: false)), "alvo morto");
    }

    [Test]
    public void ParadoDescansaDeDoisASeisSegundosAntesDePassear()
    {
        foreach (float roll in new[] { 0f, 0.999f })
        {
            var mind = new MonsterMind(MonsterTraits.None, 5f, 9f, new Same(roll));
            float waited = 0f;
            while (mind.Decide(0.05f, At(99f)) == MonsterState.Idle) waited += 0.05f;
            Assert.AreEqual(roll < 0.5f ? 2f : 6f, waited, 0.11f);
            Assert.AreEqual(MonsterState.Wander, mind.State);
            mind.Rest();
            Assert.AreEqual(MonsterState.Idle, mind.State);
        }
    }

    [Test]
    public void DesisteDeAlvoInalcancavelDepoisDeCincoSegundos()
    {
        var mind = new MonsterMind(MonsterTraits.None, 5f, 9f, new Same(0.5f));
        mind.Provoke();
        for (int i = 0; i < 9; i++) Assert.AreEqual(MonsterState.Chase, mind.Decide(0.5f, At(3f, unreachable: true)));
        Assert.AreEqual(MonsterState.Chase, mind.Decide(0.4f, At(3f)), "achou caminho: a conta recomeca");
        for (int i = 0; i < 9; i++) mind.Decide(0.5f, At(3f, unreachable: true));
        Assert.AreEqual(MonsterState.Return, mind.Decide(0.6f, At(3f, 2f, unreachable: true)));
    }

    [Test]
    public void SoODetectorEnxergaQuemEstaEscondido()
    {
        var blind = new MonsterMind(MonsterTraits.Aggressive, 4f, 9f, new Same(0.5f));
        var keen = new MonsterMind(MonsterTraits.Aggressive | MonsterTraits.Detector, 4f, 9f, new Same(0.5f));
        Assert.AreEqual(MonsterState.Idle, blind.Decide(0.1f, At(2f, hidden: true)));
        Assert.AreEqual(MonsterState.Chase, keen.Decide(0.1f, At(2f, hidden: true)));
    }

    [Test]
    public void AjudaSoVemDeQuemEstaSossegado()
    {
        var mind = new MonsterMind(MonsterTraits.Assist, 5f, 9f, new Same(0.5f));
        Assert.IsTrue(mind.Answer());
        Assert.IsFalse(mind.Answer(), "ja esta em combate");
        mind.Decide(0.1f, At(3f, 10f));
        Assert.IsFalse(mind.Answer(), "voltando para casa");
        mind.Die();
        mind.Provoke();
        Assert.AreEqual(MonsterState.Dead, mind.Decide(0.1f, At(1f)));
    }

    [Test]
    public void AlvoSoMudaComMuitoMaisDanoOuProvocacao()
    {
        var threat = new Threat<string>(10f);
        threat.Notice("ana");
        threat.Notice("bia");
        Assert.AreEqual("ana", threat.Target, "ja tinha alvo");
        threat.Hurt("bia", 5f);
        Assert.AreEqual("ana", threat.Target, "um arranhao nao muda o alvo");
        threat.Hurt("ana", 40f);
        threat.Hurt("bia", 60f);
        Assert.AreEqual("ana", threat.Target, "65 contra 40 ainda nao e muito mais");
        threat.Hurt("bia", 10f);
        Assert.AreEqual("bia", threat.Target);
        threat.Taunt("ana");
        Assert.AreEqual("ana", threat.Target);
        threat.Hurt("bia", 5f);
        Assert.AreEqual("ana", threat.Target, "a provocacao precisa durar");
        threat.Forget();
        Assert.IsNull(threat.Target);
    }

    [Test]
    public void ComportamentosDoArquivoSeCombinam()
    {
        CombatData data = CombatData.Load();
        Assert.AreEqual(MonsterTraits.Aggressive | MonsterTraits.Assist, data.Monster("mob_espinhaco").Traits);
        Assert.AreEqual(MonsterTraits.Looter, data.Monster("mob_brotolho").Traits);
        Assert.AreEqual(MonsterTraits.None, data.Monster("mob_musgorra").Traits);
        Assert.AreEqual(MonsterTraits.Aggressive, data.Monster("mob_basatu").Traits);
        Assert.AreEqual(MonsterTraits.Detector, data.Monster("mob_ramalto").Traits);
        CollectionAssert.AreEqual(new[] { "mob_ramalto", "mob_kargath" }, data.monsters.Where(m => m.boss).Select(m => m.id));
        foreach (MonsterData m in data.monsters.Where(m => m.Has(MonsterTraits.Assist))) Assert.Greater(m.help, 0f, m.name);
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
