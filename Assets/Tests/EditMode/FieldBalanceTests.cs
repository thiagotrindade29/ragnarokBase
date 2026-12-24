using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>Campos do Sul dos niveis 1 a 8: carreiras com e sem o Basatu, e caca de uma hora em cada situacao.</summary>
public partial class BalanceTests
{
    private const string Basatu = "mob_basatu", Spine = "mob_espinhaco";
    private const float Hour = 3600f, Seat = 0.7f, Sip = 0.45f;

    private struct Hunt { public float exp, fight, taken, potions, falls, gold, items; }

    /// <summary>Uma hora cacando o mesmo monstro, em grupos de foes. Com pocao, bebe em vez de descansar; o preco sai do dinheiro.</summary>
    private Hunt HuntFor(Stats hero, MonsterData m, int foes, bool potions, int seed, ICharacterView who = null)
    {
        var dice = new Dice(seed);
        Bounty bounty = tables.Bounties[m.id];
        Item flask = tables.Items["pocao"];
        var h = new Hunt();
        var body = new Fighter(hero);
        float time = 0f, fighting = 0f;
        int fights = 0;
        while (time < Hour)
        {
            void Drink() { h.gold -= flask.price; h.potions += body.Heal(flask.heal) > 0 ? 1 : 0; }
            for (float w = 0f; w < Walk || body.Hp < hero.maxHp * Seat; w += Step)
            {
                if (potions && body.Hp < hero.maxHp * Seat && body.CanHeal) Drink();
                body.Tick(Step); time += Step;
            }
            List<Fighter> enemies = Enumerable.Range(0, foes).Select(_ => new Fighter(m.stats)).ToList();
            fights++;
            int hp = body.Hp;
            while (!body.Dead && enemies.Count > 0)
            {
                float t = Exchange(body, enemies, dice, who);
                time += t; fighting += t;
                h.taken += Math.Max(0, hp - body.Hp);
                if (potions && body.Hp < hero.maxHp * Sip && body.CanHeal) Drink();
                hp = body.Hp;
            }
            int won = foes - enemies.Count, dropped = 0;
            h.exp += won * bounty.exp;
            for (int k = 0; k < won; k++) foreach (Loot l in bounty.loot) if (dice.Roll() < l.chance) { dropped++; h.gold += Best(l.item).Offer(tables.Items[l.item]); }
            h.items += dropped;
            if (body.Dead) { h.falls++; time += Trip; body = new Fighter(hero); }
            else if (dropped > 0) time += Loot;
        }
        float minutes = time / 60f;
        return new Hunt { exp = h.exp / minutes, fight = fighting / fights, taken = h.taken / fights / hero.maxHp, potions = h.potions / minutes, falls = h.falls * 60f / minutes, gold = h.gold / minutes, items = h.items / minutes };
    }

    [Test]
    public void CamposDoSulComESemOBasatu()
    {
        MonsterData[] all = monsters;
        Career[] Run() => Enumerable.Range(1, Careers).Select(s => Play(Builds["Equilibrado"], s)).ToArray();
        monsters = all.Where(m => m.id != Basatu).ToArray();
        Career[] before = Run();
        monsters = all;
        Career[] after = Run();
        double Spent(Career[] c, int l) => c.Average(x => x.reached[l + 1] - x.reached[l]);
        double Rate(Career[] c, int l) => tables.Classes["guerreiro"].growth.ExpToNext(l) / Spent(c, l) * 60;
        string Prey(Career[] c, int l) => string.Join(", ", c.SelectMany(x => x.prey[l]).GroupBy(p => p.Key).OrderByDescending(g => g.Sum(p => p.Value)).Select(g => $"{g.Key} {N(100.0 * g.Sum(p => p.Value) / c.Sum(x => x.kills[l]))}%"));
        var text = new StringBuilder("| Nível | Exp para subir | Tempo antes | Tempo agora | Exp/min antes | Exp/min agora | Mortes antes / agora | Dinheiro/min antes | Dinheiro/min agora | O que se caça agora |\n|---|---|---|---|---|---|---|---|---|---|\n");
        double Money(Career[] c, int l) => c.Average(x => x.earned[l]) / Spent(c, l) * 60;
        for (int l = 1; l <= 9; l++) text.AppendLine($"| {l} | {tables.Classes["guerreiro"].growth.ExpToNext(l)} | {Clock(Spent(before, l))} | {Clock(Spent(after, l))} | {N(Rate(before, l))} | {N(Rate(after, l))} | {N(before.Average(c => c.deaths[l]), 2)} / {N(after.Average(c => c.deaths[l]), 2)} | {N(Money(before, l))} | {N(Money(after, l))} | {Prey(after, l)} |");
        text.AppendLine($"\nAté o nível 8: antes {Clock(before.Average(c => c.reached[8]))}, agora {Clock(after.Average(c => c.reached[8]))}.");
        Write("campos_carreira", text);

        text = new StringBuilder("| Nível | Equipamento | Monstro | Quantos | Poções | Exp/min | Luta | Vida perdida por luta | Poções/min | Derrotas/h | Dinheiro/min | Itens/min |\n|---|---|---|---|---|---|---|---|---|---|---|---|\n");
        var table = new Dictionary<string, Hunt>();
        foreach (int level in new[] { 5, 6, 7, 8 })
            foreach (string gear in new[] { "inicial", "comprado", "melhor" })
            {
                Stats s = gear == "comprado" ? after[0].stats[level] : At(level, Builds["Equilibrado"], gear == "melhor").State.Stats;
                foreach (MonsterData m in monsters.Where(q => q.id != "mob_brotolho"))
                    foreach (int foes in new[] { 1, 2 })
                        foreach (bool potions in new[] { false, true })
                        {
                            Hunt h = table[$"{level} {gear} {m.id} {foes} {potions}"] = HuntFor(s, m, foes, potions, 11);
                            text.AppendLine($"| {level} | {gear} | {m.name} | {foes} | {(potions ? "sim" : "não")} | {N(h.exp)} | {N(h.fight, 1)} s | {N(100 * h.taken)}% | {N(h.potions, 1)} | {N(h.falls, 1)} | {N(h.gold)} | {N(h.items, 1)} |");
                        }
            }
        Write("campos_cenarios", text);

        Assert.Less(Spent(after, 7), Spent(before, 7), "o Basatu precisa encurtar o nivel 7");
        Assert.Greater(Spent(after, 7), Spent(before, 7) * 0.7, "sem dar experiencia de graca");
        Assert.Less(after.Average(c => c.deaths[7]), 0.5, "nivel 7 mortal demais");
        for (int l = 1; l <= 4; l++) Assert.That(Spent(after, l) / Spent(before, l), Is.InRange(0.85, 1.15), "os niveis iniciais nao podem mudar: " + l);
        for (int l = 5; l <= 8; l++) Assert.Less(Money(after, l), Money(before, l) * 1.25, "inflacao no nivel " + l);
        Hunt foe = table[$"7 comprado {Basatu} 1 False"], old = table[$"7 comprado {Spine} 1 False"];
        Assert.Greater(foe.taken, old.taken * 1.5f, "o Basatu precisa ameacar mais que o Espinhaco");
        Assert.Less(foe.gold, old.gold * 1.1f, "o Basatu nao pode ser a melhor fonte de dinheiro");
        Assert.AreEqual(0, table[$"7 inicial {Basatu} 1 False"].falls, "um contra um precisa ser possivel ate com a espada de treino");
    }

    /// <summary>
    /// Uma luta inteira contra o chefe, bebendo ate flasks pocoes quando a vida passa da metade.
    /// dodge e a chance de sair da area marcada a tempo: escapa do efeito, mas para de bater durante o aviso e mais um instante para voltar.
    /// dodge negativo = chefe sem habilidades, como era antes. who = o heroi tambem usa as habilidades dele.
    /// </summary>
    private (bool won, float seconds, int used) Challenge(Stats hero, int flasks, string potion, int seed, float dodge, ICharacterView who = null)
    {
        const float Return = 0.5f, Recover = 0.35f;
        var dice = new Dice(seed);
        var a = new Fighter(hero);
        Fighter foe = boss.NewFighter();
        var foes = new List<Fighter> { foe };
        var book = new MobSkillBook(dodge < 0f ? null : boss.skills, dice);
        MobSkill casting = null;
        float t = 0f, castLeft = 0f, busy = 0f, away = 0f;
        int used = 0;
        for (; !a.Dead && !foe.Dead; t += Step)
        {
            if (away <= 0f && !(who != null && a.Ready && Cast(a, foes, dice, who)) && a.TryBegin()) a.Strike(foes[0], dice);
            Rally(foes, foe, a, dice);
            away -= Step;
            book.Tick(Step);
            if (casting != null)
            {
                if ((castLeft -= Step) <= 0f)
                {
                    Unleash(casting, foe, foes);
                    if (casting.Area && away <= 0f) foe.Afflict(a, dice, casting);
                    casting = null;
                    busy = Recover;
                }
            }
            else if ((busy -= Step) <= 0f && !foe.Dead)
            {
                casting = book.Choose(Step, (float)foe.Hp / foe.Stats.maxHp, 1.4f);
                if (casting != null) { castLeft = casting.cast; if (casting.Area && dice.Roll() < dodge) away = casting.cast + Return; }
                else if (away <= 0f && foe.TryBegin()) foe.Strike(a, dice);
            }
            a.Tick(Step);
            foe.Tick(Step);
            if (used < flasks && a.CanHeal && a.Hp < hero.maxHp * 0.5f && a.Heal(tables.Items[potion].heal) > 0) used++;
        }
        return (!a.Dead, t, used);
    }

    /// <summary>O que a magia faz do lado do chefe: furia, couraca e reforcos, que passam a frente na fila de alvos.</summary>
    private static void Unleash(MobSkill s, Fighter foe, List<Fighter> foes)
    {
        if (s.haste > 0f || s.harden > 0f) foe.Apply(new Effect(s));
        for (int i = 0; i < s.count; i++) foes.Insert(0, CombatData.Load().Monster(s.summon).NewFighter());
    }

    /// <summary>Os reforcos tambem batem.</summary>
    private static void Rally(List<Fighter> foes, Fighter boss, Fighter hero, IDice dice)
    {
        foreach (Fighter f in foes) if (f != boss) { if (f.TryBegin()) f.Strike(hero, dice); f.Tick(Step); }
        foes.RemoveAll(f => f.Dead && f != boss);
    }

    private ICharacterView Trained(Stats s, int level, string style)
    {
        var a = new LocalAuthority(tables, new CharacterSave { classId = "guerreiro", level = level, classLevel = level, shield = "broquel" }, () => new Dice(1));
        Study(a, Styles[style].ToList());
        s.regen = a.State.Stats.regen; s.energyRegen = a.State.Stats.energyRegen; s.pulse = a.State.Stats.pulse;
        if (a.State.Skills.RankOf("pericia") is int drill && drill > 0) s.attack += tables.Skills["pericia"].ranks[drill - 1].attack;
        return a.State;
    }

    /// <summary>O chefe tem que ser um desafio do nivel 9 em diante, com preparo, e nunca virar rotina de experiencia. Desviar tem que valer a pena.</summary>
    [Test]
    public void RamaltoEChefeParaONivel9ComPocoes()
    {
        Career career = Play(Builds["Equilibrado"], 1);
        var text = new StringBuilder("| Nível | Equipamento | Os mesmos golpes, sem magias | Fica parado | Desvia 60% | Desvia sempre | Desvia 60% e usa habilidades | Sem poção, desvia 60% | Duração (60%) | Poções (parado / 60% / sempre) |\n|---|---|---|---|---|---|---|---|---|---|\n");
        var wins = new Dictionary<string, float>();
        const string Big = "pocao_grande";
        foreach (int l in new[] { 7, 8, 9, 10 })
            foreach (string gear in new[] { "comprado", "melhor" })
            {
                Stats s = Dressed(career, l, gear), trained = Copy(s);
                ICharacterView who = Trained(trained, l, "Equilibrado");
                (bool won, float seconds, int used)[] Runs(Stats h, int flasks, float dodge, ICharacterView w = null) => Enumerable.Range(1, 200).Select(i => Challenge(h, flasks, Big, i, dodge, w)).ToArray();
                var runs = new[] { Runs(s, 10, -1f), Runs(s, 10, 0f), Runs(s, 10, 0.6f), Runs(s, 10, 1f), Runs(trained, 10, 0.6f, who), Runs(s, 0, 0.6f) };
                float[] rate = runs.Select(r => r.Count(x => x.won) / 200f).ToArray();
                for (int i = 0; i < rate.Length; i++) wins[$"{l} {gear} {i}"] = rate[i];
                text.AppendLine($"| {l} | {gear} | " + string.Join(" | ", rate.Select(r => N(100 * r) + "%")) + $" | {N(runs[2].Average(x => x.seconds))} s | {N(runs[1].Average(x => x.used), 1)} / {N(runs[2].Average(x => x.used), 1)} / {N(runs[3].Average(x => x.used), 1)} |");
            }
        foreach (int l in new[] { 8, 9 })
            foreach (string style in new[] { "Equilibrado", "Espadachim" })
            {
                Stats s = Copy(Dressed(career, l, "comprado"));
                ICharacterView who = Trained(s, l, style);
                text.AppendLine($"\nNível {l}, loja, {style}, desvia 60%: {N(100f * Enumerable.Range(1, 200).Count(i => Challenge(s, 10, Big, i, 0.6f, who).won) / 200f)}%");
            }
        Write("chefe", text);
        Assert.Less(wins["9 melhor 5"], 0.2f, "sem preparo ninguem vence o chefe");
        Assert.Less(wins["7 comprado 2"], 0.5f, "cedo demais no nivel 7");
        Assert.Greater(wins["9 comprado 2"], 0.85f, "no nivel 9, com pocoes e desviando como uma pessoa, da para vencer sozinho");
        Assert.Greater(wins["9 comprado 2"], wins["9 comprado 1"] + 0.1f, "desviar tem que valer a pena");
        Stats weak = Dressed(career, 8, "comprado");
        int worst = CombatRules.Damage(boss.stats, weak, false, 1f, boss.skills.Max(k => k.power));
        Assert.Less(worst, weak.maxHp * 0.72f, "nenhuma magia derruba de uma vez quem esta no nivel 8");
        float perMinute = boss.exp / (boss.respawn / 60f), hunt = HuntFor(Dressed(career, 9, "comprado"), monsters.First(m => m.id == Basatu), 1, false, 11).exp;
        Assert.Less(perMinute, hunt * 0.15f, "esperar o chefe nao pode render mais que cacar");
        Assert.IsFalse(boss.loot.Any(d => tables.Items[d.item].Wearable), "item raro so por missao");
    }
}
