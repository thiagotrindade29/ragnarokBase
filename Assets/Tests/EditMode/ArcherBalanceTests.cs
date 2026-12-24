using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>Arqueiro: ritmo ate o nivel 10, dano comparado ao do Guerreiro e a luta em movimento contra o Ramalto.</summary>
public partial class BalanceTests
{
    private static readonly string[] BowBuild = { "precisao", "agilidade", "precisao", "vigor" }, BowLessons = { "disparo_duplo", "mira_firme", "olhos_aguia", "mira_firme", "disparo_duplo", "disparo_duplo", "foco", "saraivada", "olhos_aguia", "disparo_duplo" };
    private static int arrows; // gastas na luta que esta sendo simulada

    /// <summary>Contra um arqueiro o monstro so bate depois de atravessar a distancia do tiro. Aqui ninguem recua: o caso mais simples.</summary>
    private static Fighter Coming(Stats hero, MonsterData m)
    {
        var f = new Fighter(m.stats);
        if (hero.Ranged) f.Apply(new Effect("longe", Math.Max(0f, hero.range - m.stats.range) / m.speed, false));
        return f;
    }

    private static bool Dry(LocalAuthority a) => a.State.Archery && a.State.Count(a.State.Arrow?.id ?? "flecha_comum") < 30;

    private void Refill(LocalAuthority a)
    {
        while (a.State.Count("flecha_comum") < 200 && a.Buy("Tarin", "flecha_comum", 50) == Refusal.None) { }
        while (a.State.Count("flecha_comum") < 60 && a.Buy("Tarin", "flecha_comum", 10) == Refusal.None) { }
    }

    private LocalAuthority Archer(int level, string bow, string arrow, bool light, int classLevel = 0)
    {
        var a = new LocalAuthority(tables, new CharacterSave { classId = "arqueiro", level = level, classLevel = classLevel > 0 ? classLevel : level, weapon = bow, head = light ? "capuz_batedor" : "", armor = light ? "gibao_batedor" : "", items = new List<Stack> { new Stack { item = arrow, count = 900 } } }, () => new Dice(1));
        int turn = 0;
        Spend(a, BowBuild, ref turn);
        Study(a, BowLessons.ToList());
        return a;
    }

    /// <summary>
    /// O chefe persegue de verdade: a distancia muda a cada instante. Quem atira fica parado durante o disparo.
    /// kite = chance de aproveitar o intervalo entre dois tiros para recuar; dodge = chance de sair da area marcada.
    /// </summary>
    private (bool won, float seconds, int used, int arrows) Hunted(LocalAuthority hero, int flasks, int seed, float kite, float dodge, bool skills)
    {
        const float Run = 3.9f, Aiming = 0.5f, Recover = 0.35f;
        ICharacterView who = hero.State;
        var dice = new Dice(seed);
        Fighter a = new Fighter(who.Stats), foe = boss.NewFighter();
        var foes = new List<Fighter> { foe };
        var book = new MobSkillBook(boss.skills, dice);
        MobSkill casting = null;
        float t = 0f, d = 6f, busy = 0f, castLeft = 0f, still = 0f, flee = 0f;
        bool dodging = false, retreat = false;
        int used = 0;
        arrows = 0;
        for (; !a.Dead && !foe.Dead && t < 900f; t += Step)
        {
            still -= Step; flee -= Step; busy -= Step;
            float range = who.Stats.range;
            if (still <= 0f)
            {
                if (dodging || flee > 0f) d += Run * Step;                 // saindo da area, ou abrindo distancia
                else if (d > range) d -= Run * Step;                       // volta ao alcance
                else if (a.Ready)
                {
                    if (d < 1.9f && dice.Roll() < kite) flee = 1.6f;       // colado: corre para reabrir a distancia
                    else if (skills && Cast(a, foes, dice, who)) { still = 0.62f; retreat = dice.Roll() < kite; }
                    else if (a.TryBegin()) { a.Strike(foes[0], dice); arrows++; still = Aiming; retreat = dice.Roll() < kite; }
                }
                else if (retreat && d < range - 0.3f) d += Run * Step;     // recua enquanto rearma
            }
            Rally(foes, foe, a, dice);
            book.Tick(Step);
            if (casting != null)
            {
                if (dodging && (casting.reach > 0f || casting.Line ? casting.cast - castLeft > 0.45f : d > casting.radius)) dodging = false; // ja esta fora
                if ((castLeft -= Step) <= 0f)
                {
                    bool caught = casting.Area && (casting.reach > 0f || casting.Line ? !escaped(casting) && d <= casting.Range : d <= casting.radius);
                    Unleash(casting, foe, foes);
                    if (caught) { foe.Afflict(a, dice, casting); still = Math.Max(still, casting.stun); d = Math.Max(Math.Min(d, 1.1f), d - casting.pull); }
                    casting = null; dodging = false; busy = Recover;
                }
            }
            else if (busy <= 0f && !foe.Dead)
            {
                casting = book.Choose(Step, (float)foe.Hp / foe.Stats.maxHp, d);
                if (casting != null) { castLeft = casting.cast; dodging = away = casting.Area && dice.Roll() < dodge; }
                else if (d > boss.stats.range) d -= boss.Pace(d) * Step;
                else if (foe.TryBegin()) { foe.Strike(a, dice); busy = 0.5f; }
            }
            a.Tick(Step); foe.Tick(Step);
            if (used < flasks && a.CanHeal && a.Hp < a.Stats.maxHp * 0.5f && a.Heal(tables.Items["pocao_grande"].heal) > 0) used++;
        }
        return (foe.Dead, t, used, arrows);
    }
    private bool away;
    private bool escaped(MobSkill _) => away;

    [Test]
    public void ArqueiroContraORamalto()
    {
        var text = new StringBuilder("| Nível | Equipamento | Parado, 10 poções | Recua metade das vezes, 10 poções | Recua sempre, 10 poções | Recua sempre, sem poção | Recua metade, com habilidades, 10 poções | Duração (metade) | Poções (metade) | Flechas |\n|---|---|---|---|---|---|---|---|---|---|\n");
        var wins = new Dictionary<string, float>();
        const int Fights = 200;
        Career career = Play(BowBuild, 1, BowLessons, path: "arqueiro");
        foreach (int level in new[] { 7, 8, 9, 10 })
        foreach (string gear in new[] { "comprado", "melhor" })
        {
            LocalAuthority a = gear == "melhor" ? Archer(level, "arco_teixo", "flecha_espinho", true) : new LocalAuthority(tables, career.saves[level], () => new Dice(1));
            (bool won, float seconds, int used, int arrows)[] Runs(int flasks, float kite, bool skills) => Enumerable.Range(1, Fights).Select(i => Hunted(a, flasks, i, kite, 0.6f, skills)).ToArray();
            var runs = new[] { Runs(10, 0f, false), Runs(10, 0.5f, false), Runs(10, 1f, false), Runs(0, 1f, false), Runs(10, 0.5f, true) };
            for (int i = 0; i < runs.Length; i++) wins[$"{level} {gear} {i}"] = runs[i].Count(r => r.won) / (float)Fights;
            text.AppendLine($"| {level} | {gear}: {a.State.Worn(ItemKind.Weapon).name}, {a.State.Arrow?.name}, vida {a.State.Stats.maxHp}, ataque {a.State.Stats.attack} | " + string.Join(" | ", runs.Select(r => N(100f * r.Count(x => x.won) / Fights) + "%")) + $" | {N(runs[1].Average(r => r.seconds))} s | {N(runs[1].Average(r => r.used), 1)} | {N(runs[1].Average(r => r.arrows))} |");
        }
        Write("arqueiro_chefe", text);
        Assert.Less(wins["7 comprado 1"], 0.6f, "cedo demais no nivel 7");
        Assert.Less(wins["9 comprado 3"], 0.6f, "correr em volta nao pode vencer o chefe sem preparo");
        Assert.Greater(wins["9 comprado 4"], 0.8f, "no nivel 9, preparado, da para vencer sozinho");
        Assert.Less(wins["9 comprado 0"], wins["9 comprado 2"], "recuar tem que valer a pena");
    }

    [Test]
    public void ArqueiroAcompanhaOGuerreiro()
    {
        var text = new StringBuilder("| Nível | Guerreiro: vida / ataque / dano por segundo | Arqueiro: vida / ataque / dano por segundo | Diferença de dano | Arqueiro, vida perdida contra um Espinhaço (Guerreiro) |\n|---|---|---|---|---|\n");
        MonsterData spine = monsters.First(m => m.id == "mob_espinhaco");
        float Dps(Stats s, MonsterData m, int seed) { var dice = new Dice(seed); var a = new Fighter(s); var b = new Fighter(new Stats { maxHp = 9999999, defense = m.stats.defense, evasion = m.stats.evasion, attack = 1, interval = 99f, range = 1f }); for (float t = 0f; t < 600f; t += Step) { if (a.TryBegin()) a.Strike(b, dice); a.Tick(Step); } return (b.Stats.maxHp - b.Hp) / 600f; }
        foreach (int level in new[] { 5, 6, 7, 8, 9, 10 })
        {
            Stats w = At(level, Builds["Equilibrado"], true).State.Stats, b = Archer(level, level < 7 ? "arco_caca" : "arco_teixo", level < 5 ? "flecha_comum" : level < 7 ? "flecha_ferro" : "flecha_espinho", true).State.Stats;
            float x = Dps(w, spine, 3), y = Dps(b, spine, 3);
            text.AppendLine($"| {level} | {w.maxHp} / {w.attack} / {N(x, 1)} | {b.maxHp} / {b.attack} / {N(y, 1)} | {N(100 * (y / x - 1))}% | {N(100 * Fight(b, spine, 5).taken / b.maxHp)}% ({N(100 * Fight(w, spine, 5).taken / w.maxHp)}%) |");
            Assert.That(y / x, Is.InRange(0.8f, 1.3f), "nivel " + level);
            Assert.Less(b.maxHp, w.maxHp); Assert.Less(b.defense, w.defense);
        }
        Write("arqueiro_dano", text);
    }

    [Test]
    public void RitmoDoAprendizAoArqueiro()
    {
        Career[] bow = Enumerable.Range(1, 10).Select(i => Play(BowBuild, i, BowLessons, path: "arqueiro")).ToArray(), sword = Enumerable.Range(1, 10).Select(i => Play(Builds["Equilibrado"], i, Styles["Equilibrado"])).ToArray();
        var text = new StringBuilder("| Nível | Pelo Guerreiro | Pelo Arqueiro | Mortes por nível (Guerreiro / Arqueiro) |\n|---|---|---|---|\n");
        for (int l = 5; l <= 10; l++) { int at = l; text.AppendLine($"| {l} | {Clock(sword.Average(c => c.reached[at]))} | {Clock(bow.Average(c => c.reached[at]))} | {N(sword.Average(c => (float)c.deaths[at - 1]), 2)} / {N(bow.Average(c => (float)c.deaths[at - 1]), 2)} |"); }
        text.AppendLine($"\nFlechas gastas até o nível 10: {N(bow.Average(c => c.arrows))}. Compras da carreira 1: {string.Join(", ", bow[0].bought)}.");
        Write("arqueiro_carreira", text);
        Assert.That(bow.Average(c => c.reached[10]) / sword.Average(c => c.reached[10]), Is.InRange(0.75f, 1.25f));
        Assert.Less(bow.Average(c => (float)c.deaths.Sum()), 3f, "morre demais");
    }
}
