using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>Habilidades do Guerreiro: quanto mudam o ritmo e o perigo dos niveis 5 a 8.</summary>
public partial class BalanceTests
{
    /// <summary>Ordem em que cada estilo gasta um ponto por nivel. O que ainda nao pode ser aprendido espera a vez.</summary>
    private static readonly Dictionary<string, string[]> Styles = new Dictionary<string, string[]>
    {
        { "Equilibrado", new[] { "talho", "guarda", "talho", "folego", "giro", "brado", "talho", "guarda" } },
        { "Ataque", new[] { "talho", "talho", "giro", "talho", "giro", "talho", "giro", "talho" } },
        { "Defesa", new[] { "guarda", "guarda", "folego", "guarda", "brado", "folego", "brado", "guarda", "talho" } },
        { "Espadachim", new[] { "pericia", "talho", "pericia", "talho", "pericia", "pericia", "pericia", "talho" } },
        { "Só Talho", new[] { "talho", "talho", "talho", "talho", "talho" } }
    };

    /// <summary>Os 9 pontos do Aprendiz compram tudo o que ele tem: a ordem so muda o caminho.</summary>
    private static readonly string[] Novice = { "nocoes", "nocoes", "curativo", "corpo_mole", "nocoes", "curativo", "nocoes", "curativo", "nocoes" };

    private static void Study(LocalAuthority a, List<string> lessons)
    {
        for (string next; lessons != null && (next = lessons.FirstOrDefault(l => a.State.CanLearn(l) == Refusal.None)) != null; lessons.Remove(next)) a.Learn(next);
    }

    /// <summary>Como o jogador simulado usa as habilidades. Falso = da um golpe comum.</summary>
    private static bool Cast(Fighter a, List<Fighter> foes, IDice dice, ICharacterView who)
    {
        float worst = foes.Sum(f => Math.Max(1f, f.Stats.attack - a.Stats.defense)) / a.Stats.maxHp, blow = a.Stats.attack - foes[0].Stats.defense;
        foreach (SkillDef s in who.Skills.All.Reverse())
        {
            if (who.CanUse(s) != Refusal.None) continue;
            SkillRank r = who.Skills.Current(s);
            if (s.use == SkillUse.Mend) { if (a.Hp < a.Stats.maxHp * 0.75f && a.TryCast(s, r)) { a.Mend(r.heal); return true; } continue; }
            if (s.use == SkillUse.Dare) { if ((foes[0].Boss ? foes[0].Armor > 1f : foes[0].Hp > 4f * blow) && foes[0].Effects.All(e => e.Id != s.id) && a.TryCast(s, r)) { if (foes[0].Boss) foes[0].Soften(); else foes[0].Apply(new Effect(s.id, r)); return true; } continue; }
            if (s.use == SkillUse.Craft) continue;
            if (s.use == SkillUse.Stance && r.haste > 0f) { if (foes.Sum(f => f.Hp) > 3f * blow && a.TryCast(s, r)) { a.Apply(new Effect(s.id, r)); return true; } continue; }
            if (s.use == SkillUse.Shot || s.use == SkillUse.Rain)
            {
                if (s.use == SkillUse.Rain ? foes.Count < 2 : foes[0].Hp <= blow) continue;
                if (!a.TryCast(s, r)) continue;
                arrows += r.arrows;
                foreach (Fighter f in s.use == SkillUse.Rain ? foes.ToArray() : Enumerable.Repeat(foes[0], r.shots)) a.Strike(f, dice, s, r);
                return true;
            }
            if (s.use == SkillUse.Feign || s.use == SkillUse.Stance && r.guard <= 0f) continue; // para fugir e para andar: a simulacao nao foge nem anda
            bool wise = s.use == SkillUse.Spin ? foes.Count > 1 : s.use == SkillUse.Strike ? foes[0].Hp > blow : foes.Sum(f => f.Hp) > 2.5f * blow && worst > 0.05f && a.Hp < a.Stats.maxHp * 0.85f;
            if (!wise || !a.TryCast(s, r)) continue;
            if (s.use == SkillUse.Strike) a.Strike(foes[0], dice, s, r);
            if (s.use == SkillUse.Spin) foreach (Fighter f in foes) a.Strike(f, dice, s, r);
            if (s.use == SkillUse.Stance) a.Apply(new Effect(s.id, r));
            if (s.use == SkillUse.Shout) foreach (Fighter f in foes) f.Apply(new Effect(s.id, r));
            return true;
        }
        return false;
    }

    private static double Span(IEnumerable<Career> c, int from, int to) => c.Average(x => x.reached[to] - x.reached[from]);

    /// <summary>Limites desta etapa: cada estilo ajuda, nenhum encurta demais o caminho do 5 ao 9.</summary>
    [Test]
    public void HabilidadesNaoEncurtamDemaisOsNiveis5A8()
    {
        Career[] plain = Enumerable.Range(1, 5).Select(s => Play(Builds["Equilibrado"], s)).ToArray();
        foreach (string style in new[] { "Equilibrado", "Ataque", "Defesa", "Espadachim" })
        {
            Career[] c = Enumerable.Range(1, 5).Select(s => Play(Builds["Equilibrado"], s, Styles[style])).ToArray();
            double ratio = Span(c, 5, 9) / Span(plain, 5, 9);
            Assert.That(ratio, Is.InRange(0.80, 1.03), style);
            for (int l = 5; l <= 8; l++) Assert.Greater(Span(c, l, l + 1), 150, style + " nivel " + l);
            Assert.Less(c.Average(x => x.deaths.Sum()), 0.5, style);
        }
    }

    [Test, Explicit("Gera as tabelas do relatorio; leva cerca de um minuto")]
    public void HabilidadesNosNiveis5A8()
    {
        var text = new StringBuilder("| Estilo | Do 1 ao 5 | Nível 5 | Nível 6 | Nível 7 | Nível 8 | Do 5 ao 9 | Diferença | Derrotas | Moedas do 5 ao 8 |\n|---|---|---|---|---|---|---|---|---|---|\n");
        Career[] plain = null;
        var spans = new Dictionary<string, double>();
        foreach (var style in new[] { new KeyValuePair<string, string[]>("Sem habilidades", null) }.Concat(Styles))
        {
            Career[] c = Enumerable.Range(1, style.Value == null || style.Key == "Equilibrado" ? 16 : 10).Select(s => Play(Builds["Equilibrado"], s, style.Value)).ToArray();
            plain ??= c;
            double span = spans[style.Key] = Span(c, 5, 9);
            text.AppendLine($"| {style.Key} | {Clock(Span(c, 1, 5))} | " + string.Join(" | ", Enumerable.Range(5, 4).Select(l => Clock(Span(c, l, l + 1)))) + $" | {Clock(span)} | {N(100 * (span / Span(plain, 5, 9) - 1))}% | {N(c.Average(x => x.deaths.Sum()), 2)} | {N(c.Average(x => x.earned.Skip(5).Take(4).Sum()))} |");
        }
        Write("habilidades_carreira", text);

        Career worn = plain[0];
        text = new StringBuilder("| Nível | Situação | Sem habilidades: exp/min, luta, vida perdida, quedas/h | Equilibrado | Ataque | Defesa |\n|---|---|---|---|---|---|\n");
        for (int l = 5; l <= 8; l++)
            foreach ((string id, int foes) in new[] { (Spine, 1), (Spine, 2), (Basatu, 1), (Basatu, 2) })
            {
                MonsterData m = monsters.First(q => q.id == id);
                string Cell(string style)
                {
                    Hunt h = HuntFor(worn.stats[l], m, foes, false, 11);
                    if (style != null)
                    {
                        // mesmas pecas e pontos da carreira sem habilidades; so o aprendizado muda
                        var a = new LocalAuthority(tables, new CharacterSave { classId = "guerreiro", level = l, classLevel = l, shield = "broquel" }, () => new Dice(1));
                        Study(a, Styles[style].ToList());
                        Stats s = Copy(worn.stats[l]);
                        s.regen = a.State.Stats.regen; s.energyRegen = a.State.Stats.energyRegen;
                        h = HuntFor(s, m, foes, false, 11, a.State);
                    }
                    return $"{N(h.exp)}, {N(h.fight, 1)} s, {N(100 * h.taken)}%, {N(h.falls, 1)}";
                }
                text.AppendLine($"| {l} | {foes} x {m.name} | {Cell(null)} | {Cell("Equilibrado")} | {Cell("Ataque")} | {Cell("Defesa")} |");
            }
        Write("habilidades_cenarios", text);
    }

    private static Stats Copy(Stats s) => new Stats { maxHp = s.maxHp, attack = s.attack, defense = s.defense, accuracy = s.accuracy, evasion = s.evasion, critical = s.critical, interval = s.interval, range = s.range, regen = s.regen, maxEnergy = s.maxEnergy, energyRegen = s.energyRegen, pulse = s.pulse, stride = s.stride, rest = s.rest };
}
