using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>Equilibrio das Minas de Solverde: caca do nivel 10 ao 18 e a luta contra o Kargath, com os dados reais do jogo.</summary>
public partial class BalanceTests
{
    private const string Mines = "minas_de_solverde";
    private static readonly string[] Veteran = { "talho", "guarda", "talho", "folego", "giro", "brado", "talho", "guarda", "talho", "afronta", "talho", "guarda", "giro", "afronta", "brado", "guarda", "folego" },
        Sniper = BowLessons.Concat(new[] { "mira_firme", "foco", "disparo_duplo", "olhos_aguia", "mira_firme", "saraivada", "foco" }).ToArray();

    private static AttributeValue Plus(string kind, int grade) => new AttributeValue { id = kind, value = grade };

    /// <summary>O personagem que a ficha supoe: equipamento da loja refinado, ou as pecas das proprias Minas.</summary>
    private LocalAuthority Miner(string path, int level, int grade, bool found, string arrow = "flecha_incendiaria")
    {
        bool bow = path == "arqueiro";
        var save = new CharacterSave { classId = path, level = level, classLevel = Math.Max(5, level - 2), charm = "amuleto_presa", items = new List<Stack>() };
        save.weapon = bow ? found ? "arco_composto" : "arco_teixo" : found ? "espada_larga" : "lamina_clararrio";
        save.armor = bow ? found ? "malha_leve" : "gibao_batedor" : "peitoral_alvorecer"; save.head = bow ? "capuz_batedor" : "elmo_vigia"; save.boots = found ? "botas_minerador" : "botas_trilha";
        if (bow) { save.ammo = arrow; save.items.Add(new Stack { item = arrow, count = 900 }); } else save.shield = "guarda_folha";
        save.grades = new[] { ItemKind.Weapon, ItemKind.Armor, ItemKind.Head, ItemKind.Boots }.Concat(bow ? new string[0] : new[] { ItemKind.Shield }).Select(k => Plus(k, grade)).ToList();
        var a = new LocalAuthority(tables, save, () => new Dice(1));
        int turn = 0;
        Spend(a, bow ? BowBuild : Builds["Equilibrado"], ref turn);
        Study(a, (bow ? Sniper : Veteran).ToList());
        return a;
    }

    [Test]
    public void KargathPedePreparoEMovimento()
    {
        Settle(Mines);
        const int Fights = 80, Flasks = 12;
        var text = new StringBuilder("| Classe | Nível | Equipamento | Parado, sem habilidades | Desvia 70%, sem habilidades | Desvia 70%, com habilidades | Desvia 70%, com habilidades, sem poção | Parado, com habilidades | Desvia sempre, com habilidades | Duração | Poções |\n|---|---|---|---|---|---|---|---|---|---|---|\n");
        var wins = new Dictionary<string, float>();
        foreach (string path in new[] { "guerreiro", "arqueiro" })
            foreach ((int level, int grade, bool found) in new[] { (15, 2, false), (17, 2, false), (17, 3, false), (17, 3, true), (18, 3, true) })
            {
                LocalAuthority a = Miner(path, level, grade, found);
                Stats s = a.State.Stats;
                (bool won, float seconds, int used)[] Runs(int flasks, float dodge, bool skills) => Enumerable.Range(1, Fights).Select(i =>
                {
                    if (path == "guerreiro") return Challenge(s, flasks, "pocao_grande", i, dodge, skills ? a.State : null);
                    var h = Hunted(a, flasks, i, dodge > 0f ? 0.5f : 0f, dodge, skills);
                    return (h.won, h.seconds, h.used);
                }).ToArray();
                var runs = new[] { Runs(Flasks, 0f, false), Runs(Flasks, 0.7f, false), Runs(Flasks, 0.7f, true), Runs(0, 0.7f, true), Runs(Flasks, 0f, true), Runs(Flasks, 1f, true) };
                for (int i = 0; i < runs.Length; i++) wins[$"{path} {level} {grade} {found} {i}"] = runs[i].Count(r => r.won) / (float)Fights;
                text.AppendLine($"| {path} | {level} | {a.State.Worn(ItemKind.Weapon).name} e resto +{grade}, vida {s.maxHp}, ataque {s.attack}, defesa {s.defense} | " + string.Join(" | ", runs.Select(r => N(100f * r.Count(x => x.won) / Fights) + "%")) + $" | {N(runs[2].Average(r => r.seconds))} s | {N(runs[2].Average(r => r.used), 1)} |");
            }
        Write("minas_kargath", text);
        foreach (string path in new[] { "guerreiro", "arqueiro" })
        {
            Assert.Less(wins[$"{path} 17 3 False 0"], path == "guerreiro" ? 0.16f : 0.45f, path + ": parado e sem habilidades nao vence");
            Assert.That(wins[$"{path} 17 3 False 2"], Is.InRange(0.8f, 0.98f), path + ": preparado e desviando vence");
            Assert.Less(wins[$"{path} 17 3 False 3"], 0.4f, path + ": sem pocao e quase impossivel");
        }
        Stats weak = Miner("arqueiro", 16, 2, false).State.Stats;
        Assert.Less(CombatRules.Damage(boss.stats, weak, false, 1f, boss.skills.Max(k => k.power)), weak.maxHp * 0.75f, "o martelo nao derruba de uma vez");
    }

    [Test]
    public void CacaNasMinasLevaDoNivel10Ao18()
    {
        Settle(Mines);
        var text = new StringBuilder("| Classe | Nível | Monstro | Luta | Vida perdida | Vitórias sem poção | Exp./hora | Minutos para subir |\n|---|---|---|---|---|---|---|---|\n");
        var total = new Dictionary<string, float>();
        var lost = new Dictionary<string, float>();
        foreach (string path in new[] { "guerreiro", "arqueiro" })
        {
            total[path] = 0f;
            for (int level = 10; level < 18; level++)
            {
                LocalAuthority a = Miner(path, level, level < 13 ? 1 : 2, level >= 15, "flecha_ferro");
                Stats s = a.State.Stats;
                int need = tables.Classes[path].growth.ExpToNext(level);
                float best = 0f;
                MonsterData old = CombatData.Load().Monster(Basatu);
                Duel was = Fight(s, old, 7, 1, a.State);
                float basatu = 3600f / (was.seconds + Walk * 1.6f + Loot) * old.exp;
                text.AppendLine($"| {path} | {level} | {old.name}, nos Campos | {N(was.seconds, 1)} s | {N(100 * was.taken / s.maxHp)}% | {N(100 * was.wins)}% | {N(basatu)} | {N(need / basatu * 60f)} |");
                foreach (MonsterData m in monsters)
                {
                    Duel d = Fight(s, m, 7, 1, a.State);
                    float rest = d.taken / tables.Items["pocao_grande"].heal * 1.2f, hour = 3600f / (d.seconds + Walk * 1.6f + Loot + rest) * m.exp * d.wins;
                    if (d.wins > 0.9f) best = Math.Max(best, hour);
                    lost[$"{path} {level} {m.id}"] = d.taken / s.maxHp;
                    text.AppendLine($"| {path} | {level} | {m.name} | {N(d.seconds, 1)} s | {N(100 * d.taken / s.maxHp)}% | {N(100 * d.wins)}% | {N(hour)} | {N(need / hour * 60f)} |");
                }
                Assert.That(best / basatu, Is.InRange(1.1f, 2.2f), $"{path} nivel {level}: as Minas precisam render mais que o Basatu, sem exagero");
                total[path] += need / best * 60f;
            }
            text.AppendLine($"\n{path}: do 10 ao 18 no melhor monstro de cada nível, {N(total[path])} minutos de caça.\n");
        }
        Write("minas_caca", text);
        Assert.That(total["arqueiro"] / total["guerreiro"], Is.InRange(0.7f, 1.35f), "as duas classes sobem em ritmo parecido");
        foreach (string path in new[] { "guerreiro", "arqueiro" }) Assert.Less(lost[path + " 10 mob_morcego"], lost[path + " 10 mob_sentinela"], "o leste e mais perigoso que a entrada");
        float perMinute = boss.exp / (boss.respawn / 60f);
        Assert.Less(perMinute, 24000f / total["guerreiro"] * 0.6f, "esperar o chefe nao pode render mais que cacar");
    }

    [Test]
    public void FlechaCertaValeNasMinas()
    {
        Settle(Mines);
        var text = new StringBuilder("| Monstro | Flecha de ferro | Incendiária | de vento | de espinho |\n|---|---|---|---|---|\n");
        float Time(MonsterData m, string arrow) => Fight(Miner("arqueiro", 15, 2, false, arrow).State.Stats, m, 5).seconds;
        foreach (MonsterData m in monsters.Append(boss)) text.AppendLine($"| {m.name} | " + string.Join(" | ", new[] { "flecha_ferro", "flecha_incendiaria", "flecha_vento", "flecha_espinho" }.Select(f => N(Fight(Miner("arqueiro", 15, 2, false, f).State.Stats, new MonsterData { stats = m.stats, speed = m.speed }, 5).seconds, 1) + " s")) + " |");
        Write("minas_flechas", text);
        MonsterData golem = monsters.First(m => m.id == "mob_golem"), bat = monsters.First(m => m.id == "mob_morcego"), guard = monsters.First(m => m.id == "mob_sentinela");
        Assert.Less(Time(golem, "flecha_incendiaria"), Time(golem, "flecha_ferro") * 0.8f); Assert.Less(Time(bat, "flecha_espinho"), Time(bat, "flecha_ferro") * 0.85f); Assert.Less(Time(guard, "flecha_vento"), Time(guard, "flecha_incendiaria") * 0.6f);
    }
}
