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
        // compara a chegada do Basatu; o Ramalto veio depois e tem a propria comparacao, logo abaixo
        MonsterData[] all = monsters = monsters.Where(m => m.id != "mob_ramalto").ToArray();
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

    /// <summary>O Ramalto e do nivel 9: nao pode mudar o ritmo dos niveis 1 a 7 nem virar atalho de experiencia ou de dinheiro nos seguintes. A terceira carreira ignora o Basatu e insiste no Ramalto.</summary>
    [Test]
    public void CamposDoSulComESemORamalto()
    {
        MonsterData[] all = monsters;
        MonsterData stag = all.First(m => m.id == "mob_ramalto");
        Career[] Run() => Enumerable.Range(1, Careers).Select(s => Play(Builds["Equilibrado"], s)).ToArray();
        monsters = all.Where(m => m != stag).ToArray();
        Career[] before = Run();
        monsters = all.Where(m => m.id != Basatu).ToArray();
        Career[] keen = Run();
        monsters = all;
        Career[] after = Run();
        double Spent(Career[] c, int l) => c.Average(x => x.reached[l + 1] - x.reached[l]);
        double Money(Career[] c, int l) => c.Average(x => x.earned[l]) / Spent(c, l) * 60;
        double Share(int l) => 100.0 * after.Sum(x => x.prey[l].TryGetValue(stag.name, out int n) ? n : 0) / after.Sum(x => x.kills[l]);
        var text = new StringBuilder("| Nível | Tempo sem ele | Tempo com ele | Insistindo nele | Dinheiro/min sem | Dinheiro/min com | Insistindo nele | Ramaltos entre as caças | Derrotas sem / com / insistindo |\n|---|---|---|---|---|---|---|---|---|\n");
        for (int l = 1; l <= 9; l++) text.AppendLine($"| {l} | {Clock(Spent(before, l))} | {Clock(Spent(after, l))} | {Clock(Spent(keen, l))} | {N(Money(before, l))} | {N(Money(after, l))} | {N(Money(keen, l))} | {N(Share(l))}% | {N(before.Average(c => c.deaths[l]), 2)} / {N(after.Average(c => c.deaths[l]), 2)} / {N(keen.Average(c => c.deaths[l]), 2)} |");
        text.AppendLine("\n| Nível | Equipamento | Contra um | Vida perdida |\n|---|---|---|---|");
        foreach (int l in new[] { 7, 8, 9 })
            foreach (string gear in new[] { "inicial", "comprado", "melhor" })
            {
                Stats s = Dressed(after[0], l, gear);
                Duel d = Fight(s, stag, 7);
                text.AppendLine($"| {l} | {gear} | {Verdict(d, s)} | {N(100 * d.taken / s.maxHp)}% |");
            }
        Write("ramalto", text);

        for (int l = 1; l <= 7; l++) Assert.That(Spent(after, l) / Spent(before, l), Is.InRange(0.85, 1.15), "o ritmo mudou no nivel " + l);
        for (int l = 5; l <= 9; l++)
        {
            Assert.Greater(Spent(keen, l), Spent(before, l) * 0.7, "insistir no Ramalto virou atalho no nivel " + l);
            Assert.Less(Money(keen, l), Money(before, l) * 1.25, "insistir no Ramalto virou inflacao no nivel " + l);
        }
        for (int l = 8; l <= 9; l++)
        {
            Assert.Greater(Spent(after, l), Spent(before, l) * 0.7, "experiencia de graca no nivel " + l);
            Assert.Less(Money(after, l), Money(before, l) * 1.25, "inflacao no nivel " + l);
            Assert.Less(after.Average(c => c.deaths[l]), 0.5, "mortal demais no nivel " + l);
        }
        Stats nine = Dressed(after[0], 9, "melhor");
        Assert.That(Verdict(Fight(nine, stag, 7), nine), Is.EqualTo("fácil").Or.EqualTo("justo"), "e a caca segura do nivel 9");
    }
}
