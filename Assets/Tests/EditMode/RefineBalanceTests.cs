using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>Refino com o Dorn: quanto custa e quanto muda o ritmo e o perigo dos niveis 5 a 8.</summary>
public partial class BalanceTests
{
    /// <summary>Em que ordem cada jogador simulado refina o que veste. Nulo = vende os minerais, como antes.</summary>
    private static readonly Dictionary<string, string[]> Smiths = new Dictionary<string, string[]>
    {
        { "Arma primeiro", new[] { ItemKind.Weapon, ItemKind.Armor, ItemKind.Shield, ItemKind.Head, ItemKind.Boots } },
        { "Proteção primeiro", new[] { ItemKind.Armor, ItemKind.Shield, ItemKind.Head, ItemKind.Boots, ItemKind.Weapon } },
        { "O que render mais por moeda", new[] { Thrifty, ItemKind.Weapon, ItemKind.Armor, ItemKind.Shield, ItemKind.Head, ItemKind.Boots } }
    };

    /// <summary>Vitorias entre uma ida a cidade e outra, igual em todos os estilos: a viagem custa mais tempo que o refino economiza.</summary>
    private const int Routine = 25;

    /// <summary>O melhor alvo agora: na ordem do estilo, a primeira peca que da para refinar.</summary>
    private static Item Refinable(LocalAuthority a, string[] order) => order?.Select(a.State.Worn).FirstOrDefault(i => i != null && a.State.CanRefine(i, true) == Refusal.None);

    private const string Thrifty = "economico";

    private static bool Kept(string item, string[] order) => order != null && (item == "basalto" || item == "nucleo");

    /// <summary>
    /// O economico compara o que cada moeda rende. Refina enquanto isso rende mais que a melhor peca da loja;
    /// depois, se vender os minerais ja paga a peca, vende.
    /// </summary>
    private void Invest(LocalAuthority a, string[] order, Career c, int level)
    {
        float Gain(Item i) => Value(a.State.Preview(i)) - Value(a.State.Stats);
        float Yield(Item i)
        {
            RefineStep s = tables.Refining.Next(i);
            float cost = s.gold + s.needs.Sum(n => n.count * Best(n.item).Offer(tables.Items[n.item]));
            return Gain(tables.Items[Refining.Id(i.Origin, i.Grade + 1)]) * s.chance / cost;
        }
        while (true)
        {
            Item dream = Upgrade(a, int.MaxValue);
            float bar = dream == null ? 0f : Gain(dream) / dream.price;
            Item best = order.Select(a.State.Worn).Where(i => i != null && a.State.CanRefine(i, true) == Refusal.None).OrderByDescending(Yield).FirstOrDefault();
            if (best == null || Yield(best) < bar) break;
            Try(a, best, c, level);
        }
        int minerals = a.State.Items.Where(s => Kept(s.item, order)).Sum(s => s.count * Best(s.item).Offer(tables.Items[s.item]));
        if (Upgrade(a, a.State.Gold) == null && Upgrade(a, a.State.Gold + minerals) != null)
            foreach (Stack s in a.State.Items.Where(s => Kept(s.item, order)).ToArray()) a.Sell(Best(s.item).npc, s.item, s.count);
    }

    private void Forge(LocalAuthority a, string[] order, Career c, int level)
    {
        for (Item i; (i = Refinable(a, order)) != null;)
            Try(a, i, c, level);
    }

    private void Try(LocalAuthority a, Item i, Career c, int level)
    {
        int gold = a.State.Gold, shards = a.State.Count("basalto");
        RefineResult r = a.Refine(tables.Refining.npc, i.id, true);
        Assert.AreEqual(Refusal.None, r.refusal);
        c.tries[level]++; if (!r.success) c.fails[level]++;
        c.paid[level] += gold - a.State.Gold; c.shards[level] += shards - a.State.Count("basalto");
    }

    private static string Grades(LocalAuthority a) => string.Join(" ", ItemKind.Worn.Select(a.State.Worn).Where(i => i != null && i.Grade > 0).Select(i => i.name));
    private static double Sum(Career[] c, Func<Career, int[]> of) => c.Average(x => of(x).Skip(5).Take(4).Sum());

    /// <summary>Limites desta etapa: refinar nao atrasa quem escolhe bem nem encurta demais o caminho do 5 ao 9.</summary>
    [Test]
    public void RefinoMantemORitmoDosNiveis5A8()
    {
        Career[] Run(string[] refine) => Enumerable.Range(1, 4).Select(s => Play(Builds["Equilibrado"], s, Styles["Equilibrado"], refine, Routine)).ToArray();
        double plain = Span(Run(null), 5, 9);
        foreach (var smith in Smiths)
        {
            Career[] c = Run(smith.Value);
            Assert.That(Span(c, 5, 9) / plain, Is.InRange(0.88, 1.10), smith.Key);
            Assert.Greater(Sum(c, x => x.tries), 1, smith.Key + " chega a refinar");
            Assert.Less(c.Average(x => x.deaths.Sum()), 0.5, smith.Key);
        }
    }

    [Test, Explicit("Gera as tabelas do relatorio do refino")]
    public void RefinoNosNiveis5A8()
    {
        var text = new StringBuilder("| Estilo | Nível 5 | Nível 6 | Nível 7 | Nível 8 | Nível 9 | Do 5 ao 9 | Diferença | Derrotas | Tentativas (falhas) | Moedas no refino | Fragmentos usados | Vida / ataque / defesa no nível 9 |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|\n");
        Career[] plain = null;
        foreach (var smith in new[] { new KeyValuePair<string, string[]>("Sem refino", null) }.Concat(Smiths))
        {
            Career[] c = Enumerable.Range(1, 14).Select(s => Play(Builds["Equilibrado"], s, Styles["Equilibrado"], smith.Value, Routine)).ToArray();
            plain ??= c;
            text.AppendLine($"| {smith.Key} | " + string.Join(" | ", Enumerable.Range(5, 5).Select(l => Clock(Span(c, l, l + 1)))) + $" | {Clock(Span(c, 5, 9))} | {N(100 * (Span(c, 5, 9) / Span(plain, 5, 9) - 1))}% | {N(c.Average(x => x.deaths.Sum()), 2)} | {N(Sum(c, x => x.tries), 1)} ({N(Sum(c, x => x.fails), 1)}) | {N(Sum(c, x => x.paid))} | {N(Sum(c, x => x.shards), 1)} | {N(c.Average(x => x.stats[9].maxHp))} / {N(c.Average(x => x.stats[9].attack), 1)} / {N(c.Average(x => x.stats[9].defense), 1)} |");
            if (smith.Value != null) text.AppendLine($"<!-- {smith.Key}, nivel 9: " + string.Join("; ", c.Take(5).Select(x => x.grades[9])) + " -->");
        }
        Write("refino_carreira", text);

        text = new StringBuilder("| Nível | Situação | Peças no grau 0 | Tudo no +2 | Tudo no +3 | Tudo no +5 |\n|---|---|---|---|---|---|\n");
        for (int l = 6; l <= 8; l++)
            foreach ((string id, int foes) in new[] { (Spine, 1), (Basatu, 1), (Basatu, 2) })
            {
                MonsterData m = monsters.First(q => q.id == id);
                string Cell(int grade)
                {
                    LocalAuthority a = Equipped(l, grade);
                    Study(a, Styles["Equilibrado"].ToList());
                    Hunt h = HuntFor(a.State.Stats, m, foes, false, 11, a.State);
                    return $"{N(h.exp)} exp/min, {N(h.fight, 1)} s, {N(100 * h.taken)}%, {N(h.falls, 1)} quedas/h";
                }
                text.AppendLine($"| {l} | {foes} x {m.name} | {Cell(0)} | {Cell(2)} | {Cell(3)} | {Cell(5)} |");
            }
        Write("refino_cenarios", text);

        // custo medio de levar cada peca ate cada grau
        text = new StringBuilder("| Até o grau | Moedas | Fragmentos | Núcleos | Basatús para juntar |\n|---|---|---|---|---|\n");
        double gold = 0, shards = 0, cores = 0;
        Loot[] drops = tables.Bounties[Basatu].loot;
        for (int g = 0; g < tables.Refining.steps.Length; g++)
        {
            RefineStep s = tables.Refining.steps[g];
            double Need(string id) => s.needs.Where(n => n.item == id).Sum(n => n.count) / s.chance;
            gold += s.gold / s.chance; shards += Need("basalto"); cores += Need("nucleo");
            text.AppendLine($"| +{g + 1} | {N(gold)} | {N(shards, 1)} | {N(cores, 1)} | {N(Math.Max(shards / drops.First(d => d.item == "basalto").chance, cores / drops.First(d => d.item == "nucleo").chance))} |");
        }
        Write("refino_custos", text);
    }

    /// <summary>Personagem com o que costuma ter comprado no nivel, tudo no mesmo grau.</summary>
    private LocalAuthority Equipped(int level, int grade)
    {
        var a = new LocalAuthority(tables, new CharacterSave
        {
            level = level, weapon = level >= 7 ? "espada_aco" : "espada_ferro", shield = "broquel", head = "elmo_vigia", armor = level >= 7 ? "malha" : "colete", boots = "botas_trilha",
            grades = new[] { ItemKind.Weapon, ItemKind.Shield, ItemKind.Head, ItemKind.Armor, ItemKind.Boots }.Select(k => new AttributeValue { id = k, value = grade }).ToList()
        }, () => new Dice(1));
        int turn = 0;
        Spend(a, Builds["Equilibrado"], ref turn);
        return a;
    }
}
