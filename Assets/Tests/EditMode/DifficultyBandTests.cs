using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>
/// Analise da faixa de dificuldade de cada monstro e da experiencia recebida nos niveis 5 a 8.
/// So mede: as variantes de experiencia existem apenas na memoria do teste e os dados do jogo nao mudam.
/// </summary>
public partial class BalanceTests
{
    /// <summary>Parte da vida perdida em uma luta que separa facil, justo e arriscado.</summary>
    private const float EasyBelow = 0.08f, RiskyAbove = 0.35f;

    private static string Verdict(Duel d, Stats hero) => d.wins < 0.97f ? "mortal" : d.taken / hero.maxHp > RiskyAbove ? "arriscado" : d.taken / hero.maxHp < EasyBelow ? "fácil" : "justo";

    [Test]
    public void FaixaDeDificuldadeEExperienciaDosNiveis5A8()
    {
        Growth growth = tables.Classes["guerreiro"].growth;
        Career career = Play(Builds["Equilibrado"], 1);

        var text = new StringBuilder("| Monstro | Equipamento | " + string.Join(" | ", Enumerable.Range(1, 10).Select(l => "Nv " + l)) + " |\n|---|---|" + string.Concat(Enumerable.Repeat("---|", 10)) + "\n");
        foreach (MonsterData m in monsters)
            foreach (string gear in new[] { "inicial", "comprado", "melhor" })
                text.AppendLine($"| {m.name} | {gear} | " + string.Join(" | ", Enumerable.Range(1, 10).Select(l =>
                {
                    Stats s = Dressed(career, l, gear);
                    Duel d = Fight(s, m, 7);
                    return $"{Verdict(d, s)} {N(100 * d.taken / s.maxHp)}%";
                })) + " |");
        Write("faixas", text);

        text = new StringBuilder("| Nível | Monstro | Exp por vitória | Parte do nível | Vitórias para subir | Exp/min | Tempo para subir | Luta | Vida perdida |\n|---|---|---|---|---|---|---|---|---|\n");
        for (int l = 5; l <= 8; l++)
            foreach (MonsterData m in monsters)
            {
                Stats s = Dressed(career, l, "comprado");
                Hunt h = HuntFor(s, m, 1, false, 11);
                int need = growth.ExpToNext(l), exp = tables.Bounties[m.id].exp;
                text.AppendLine($"| {l} | {m.name} | {exp} | {N(100.0 * exp / need, 1)}% | {N(System.Math.Ceiling((double)need / exp))} | {N(h.exp)} | {Clock(60.0 * need / h.exp)} | {N(h.fight, 1)} s | {N(100 * h.taken)}% |");
            }
        Write("exp_5_a_8", text);

        MonsterData basatu = monsters.First(m => m.id == Basatu);
        Stats seven = Dressed(career, 7, "comprado");
        Assert.AreEqual("justo", Verdict(Fight(seven, basatu, 7), seven), "o Basatu e o monstro do nivel 7");
    }

    /// <summary>Quanto a recompensa do Basatu pesa no ritmo. Demora cerca de 30 s, por isso so roda quando pedido.</summary>
    [Test, Explicit]
    public void RitmoDosNiveis5A8ComOutrasRecompensasDoBasatu()
    {
        var text = new StringBuilder("| Exp do Basatú | Nível 5 | Nível 6 | Nível 7 | Nível 8 | Do 5 ao 9 | Mais rápida e mais lenta | Derrotas do 5 ao 8 |\n|---|---|---|---|---|---|---|---|\n");
        MonsterData foe = monsters.First(m => m.id == Basatu);
        int real = foe.exp;
        try
        {
            foreach (int exp in new[] { 72, 82, real, 102 })
            {
                foe.exp = tables.Bounties[Basatu].exp = exp;
                Career[] c = Enumerable.Range(1, Careers).Select(s => Play(Builds["Equilibrado"], s)).ToArray();
                float Span(Career x) => x.reached[9] - x.reached[5];
                text.AppendLine($"| {exp}{(exp == real ? " (atual)" : "")} | " + string.Join(" | ", Enumerable.Range(5, 4).Select(l => Clock(c.Average(x => x.reached[l + 1] - x.reached[l])))) + $" | {Clock(c.Average(Span))} | {Clock(c.Min(Span))} a {Clock(c.Max(Span))} | {N(c.Average(x => x.deaths.Skip(5).Take(4).Sum()), 2)} |");
            }
        }
        finally { foe.exp = tables.Bounties[Basatu].exp = real; }
        Write("exp_variantes", text);
    }

    private Stats Dressed(Career c, int level, string gear) => gear == "comprado" ? c.stats[level] : At(level, Builds["Equilibrado"], gear == "melhor").State.Stats;
}
