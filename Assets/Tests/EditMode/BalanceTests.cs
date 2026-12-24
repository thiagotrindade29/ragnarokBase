using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;

/// <summary>
/// Balanceamento do Guerreiro: carreiras inteiras do nivel 1 ao 10 com as regras e os dados reais do jogo.
/// O jogador simulado anda, luta, pega o que cai, volta a cidade, vende, compra e distribui pontos.
/// As tabelas ficam em Temp/balanceamento.md.
/// </summary>
public partial class BalanceTests
{
    // o que a simulacao supoe sobre o jogador; o resto vem dos dados. Walk foi calibrado com a caca automatica na cena real
    private const float Walk = 3f, Loot = 1.5f, Trip = 75f, Step = 0.05f;
    /// <summary>Chance de um segundo monstro agressivo entrar na luta. Na cena real, os Espinhacos atacam juntos.</summary>
    private const float Company = 0.4f, Pack = 0.6f; // Pack: quando o bando atende ao chamado
    private const int Careers = 30, Duels = 250;
    private static readonly int[] Marks = { 1, 3, 5, 7, 10 };
    private static readonly Dictionary<string, string[]> Builds = new Dictionary<string, string[]>
    {
        { "Equilibrado", new[] { "forca", "vigor", "agilidade", "forca", "vigor", "precisao" } }, { "Só Força", new[] { "forca" } }, { "Só Vigor", new[] { "vigor" } },
        { "Só Agilidade", new[] { "agilidade" } }, { "Só Precisão", new[] { "precisao" } }, { "Só Sorte", new[] { "sorte" } }, { "Sem gastar", new string[0] }
    };

    private GameTables tables;
    private MonsterData[] monsters; // so os comuns: o chefe volta a cada meia hora e nao e caca de rotina
    private MonsterData boss;
    private MapZone[] zones;

    [SetUp]
    public void Prepare() { tables = GameData.Load().Tables; Settle("campos_do_sul"); }

    /// <summary>Monstros e chefe do mapa em que a simulacao acontece.</summary>
    private void Settle(string map)
    {
        zones = MapData.Parse(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Maps/" + map)).zones;
        MonsterData[] here = CombatData.Load().monsters.Where(m => zones.Any(z => z.monster == m.id)).ToArray();
        boss = here.Single(m => m.boss);
        monsters = here.Where(m => !m.boss).ToArray();
    }

    private struct Duel { public float seconds, taken, wins; }

    /// <summary>Media de muitos duelos: tempo, vida perdida e vitorias, sem pocao.</summary>
    private static Duel Fight(Stats hero, MonsterData m, int seed, int foes = 1, ICharacterView who = null)
    {
        var dice = new Dice(seed);
        var sum = new Duel();
        for (int i = 0; i < Duels; i++)
        {
            var a = new Fighter(hero);
            var b = Enumerable.Range(0, foes).Select(_ => Coming(hero, m)).ToList();
            float t = 0f;
            while (!a.Dead && b.Count > 0) t += Exchange(a, b, dice, who);
            sum.seconds += t; sum.taken += hero.maxHp - a.Hp; if (b.Count == 0) sum.wins++;
        }
        return new Duel { seconds = sum.seconds / Duels, taken = sum.taken / Duels, wins = sum.wins / Duels };
    }

    /// <summary>Um instante da luta: o heroi bate no primeiro, todos batem no heroi, e os mortos saem da lista.</summary>
    private static float Exchange(Fighter a, List<Fighter> foes, IDice dice, ICharacterView who = null)
    {
        if (!(who != null && a.Ready && Cast(a, foes, dice, who)) && a.TryBegin()) { a.Strike(foes[0], dice); if (a.Stats.Ranged) arrows++; }
        foreach (Fighter b in foes) { if (b.TryBegin()) b.Strike(a, dice); b.Tick(Step); }
        a.Tick(Step);
        foes.RemoveAll(b => b.Dead);
        return Step;
    }

    private static void Spend(LocalAuthority a, string[] build, ref int turn)
    {
        while (build.Length > 0 && a.Raise(build[turn % build.Length]) == Refusal.None) turn++;
    }

    private static float Value(Stats s) => (float)Math.Sqrt(s.attack * (1f + s.critical) / s.interval * (s.maxHp * (1f + s.defense * 0.09f + s.evasion * 0.012f)));

    private class Career
    {
        public float[] reached = new float[11]; public int[] kills = new int[11], deaths = new int[11], earned = new int[11];
        public string[] target = new string[11];
        public Dictionary<string, int>[] prey = Enumerable.Range(0, 11).Select(_ => new Dictionary<string, int>()).ToArray();
        public int[] potions = new int[11];
        public List<string> bought = new List<string>(); public int gearDrops, totalKills;
        public Stats[] stats = new Stats[11];
        public int[] tries = new int[11], fails = new int[11], paid = new int[11], shards = new int[11]; public string[] grades = new string[11];
        public int[] studied = new int[11]; public float promoted; public int promotedAt, arrows; public CharacterSave[] saves = new CharacterSave[11]; // hora e nivel da troca de classe
    }

    /// <summary>So ha companhia onde a area tem mais de um monstro agressivo; cada Basatu guarda um territorio sozinho.</summary>
    private bool Crowds(MonsterData m) => m.Has(MonsterTraits.Aggressive) && zones.Any(z => z.monster == m.id && z.max > 1);

    private Career Play(string[] build, int seed, string[] learn = null, string[] refine = null, int routine = 0, string start = "aprendiz", string path = "guerreiro")
    {
        var dice = new Dice(seed);
        var a = new LocalAuthority(tables, new CharacterSave { classId = start, weapon = "espada_treino", items = new List<Stack> { new Stack { item = "fruta", count = 3 } } }, () => dice);
        var c = new Career();
        var body = new Fighter(a.State.Stats);
        List<string> lessons = learn?.ToList();
        ICharacterView who = learn == null ? null : a.State;
        float time = 0f;
        int turn = 0, sinceTown = 0, level = 0;
        MonsterData[] ranking = null;
        var gone = monsters.ToDictionary(m => m, _ => new List<float>()); // horario em que cada derrotado volta
        while (a.State.Level < 10 && time < 6 * 3600f)
        {
            Study(a, Novice.ToList());
            Study(a, lessons);
            ClassDef next = tables.Classes.Values.FirstOrDefault(q => q.from == a.State.Class.id && q.id == path);
            if (next != null && a.Promote(next.trainer, next.id) == Refusal.None) { time += Trip; c.promoted = time; c.promotedAt = a.State.Level; ranking = null; }
            if (level != a.State.Level || ranking == null)
            {
                level = a.State.Level;
                Spend(a, build, ref turn);
                Study(a, lessons);
                body.Retune(a.State.Stats);
                c.reached[level] = time; c.studied[level] = a.State.ClassLevel;
                c.stats[level] = a.State.Stats; c.saves[level] = a.Snapshot(0);
                c.grades[level] = Grades(a);
                // presas por rendimento, entre as que nao custam mais de 65% da vida
                ranking = monsters.Select(m => (m, d: Fight(a.State.Stats, m, 7, 1, who), crowd: Fight(a.State.Stats, m, 7, Crowds(m) ? 2 : 1, who))).Where(x => x.crowd.wins > 0.97f && x.crowd.taken < a.State.Stats.maxHp * 0.65f)
                    .OrderByDescending(x => x.m.exp / (x.d.seconds + Walk + Loot + Math.Max(0f, x.d.taken / a.State.Stats.maxHp - 0.15f) / a.State.Stats.regen)).Select(x => x.m).DefaultIfEmpty(monsters[0]).ToArray();
                c.target[level] = ranking[0].name;
            }
            // a melhor presa que ainda esta viva no mapa; se todas acabaram, a primeira que voltar
            foreach (List<float> back in gone.Values) back.RemoveAll(t => t <= time);
            MonsterData prey = ranking.FirstOrDefault(m => gone[m].Count < zones.Where(z => z.monster == m.id).Sum(z => z.max)) ?? monsters[0];
            // descansa ate 70% e caminha ate o proximo
            for (float w = 0f; w < Walk || body.Hp < body.Stats.maxHp * 0.7f; w += Step) { body.Seated = w >= Walk; body.Tick(Step); time += Step; } // descansa sentado
            body.Seated = false;
            int foes = Crowds(prey) && dice.Roll() < (prey.Has(MonsterTraits.Assist) ? Pack : Company) ? 2 : 1;
            List<Fighter> enemies = Enumerable.Range(0, foes).Select(_ => Coming(body.Stats, prey)).ToList();
            arrows = 0;
            while (!body.Dead && enemies.Count > 0)
            {
                time += Exchange(body, enemies, dice, who);
                if (body.Hp < body.Stats.maxHp * 0.3f && body.CanHeal && !body.Dead)
                    foreach (string potion in new[] { "pocao", "fruta" }) if (a.Consume(potion, out int heal) == Refusal.None) { body.Heal(heal); c.potions[level]++; break; }
            }
            if (arrows > 0) { c.arrows += arrows; a.Shoot(Math.Min(arrows, a.State.Count(a.State.Arrow?.id ?? "flecha_comum"))); }
            if (body.Dead) { c.deaths[level]++; time += Trip / 2f; body = new Fighter(a.State.Stats); continue; }
            for (; foes > 0; foes--)
            {
                c.kills[level]++; c.totalKills++; sinceTown++;
                c.prey[level][prey.name] = c.prey[level].TryGetValue(prey.name, out int n) ? n + 1 : 1;
                gone[prey].Add(time + prey.respawn);
                Reward r = a.Defeat(prey.id);
                foreach (Drop d in r.drops) { a.PickUp(d.id); if (tables.Items[d.item].Wearable) c.gearDrops++; }
                if (r.drops.Count > 0) time += Loot;
            }
            foreach (Stack s in a.State.Items.ToArray()) if (tables.Items[s.item].Wearable && Worth(a, tables.Items[s.item])) a.Wear(s.item);
            body.Retune(a.State.Stats);
            // volta a cidade quando ja da para melhorar algo, ou para esvaziar a mochila
            int purse = a.State.Gold + a.State.Items.Where(s => Sellable(s.item) && !Kept(s.item, refine)).Sum(s => s.count * Best(s.item).Offer(tables.Items[s.item]));
            // routine > 0: volta sempre depois de tantas vitorias, para comparar estilos com as mesmas viagens
            if (routine > 0 ? sinceTown < routine : sinceTown < 12 && !Dry(a) || !(Dry(a) || Upgrade(a, purse) != null || sinceTown >= 60)) continue;
            sinceTown = 0; time += Trip;
            int before = a.State.Gold;
            foreach (Stack s in a.State.Items.Where(s => Sellable(s.item) && !Kept(s.item, refine)).ToArray()) a.Sell(Best(s.item).npc, s.item, s.count);
            if (refine != null && refine[0] == Thrifty) Invest(a, refine, c, level);
            c.earned[level] += a.State.Gold - before;
            for (Item up; (up = Upgrade(a, a.State.Gold)) != null;)
            {
                Assert.AreEqual(Refusal.None, a.Buy(tables.Shops.Values.First(s => s.sells.Contains(up.id)).npc, up.id, 1));
                string old = a.State.Worn(up.kind)?.id;
                Assert.AreEqual(Refusal.None, a.Wear(up.id));
                if (old != null && Refining.Grade(old) > 0 && a.Inherit("Ferreiro Dorn", old, false, up.id, true) == Refusal.None) old = Refining.Origin(old);
                if (old != null) a.Sell("Ferreiro Dorn", old, 1);
                c.bought.Add($"{up.name} (nv {a.State.Level})");
            }
            Forge(a, refine, c, level);
            if (a.State.Archery) Refill(a);
            while (a.State.Count("pocao") < 3 && a.Buy("Sábia Nerith", "pocao", 1) == Refusal.None) { }
            body.Retune(a.State.Stats); body.Restore();
        }
        c.reached[10] = time; c.studied[10] = a.State.ClassLevel;
        c.stats[10] = a.State.Stats; c.saves[10] = a.Snapshot(0);
        return c;
    }

    private bool Worth(LocalAuthority a, Item i) => a.State.CanWear(i) == Refusal.None && Value(a.State.Preview(i)) > Value(a.State.Stats) * 1.01f;
    private bool Sellable(string id) => tables.Items[id].kind != ItemKind.Potion && tables.Items[id].kind != ItemKind.Ammo;
    private Shop Best(string id) => tables.Shops.Values.Where(s => s.Wants(tables.Items[id])).OrderByDescending(s => s.Offer(tables.Items[id])).First();
    private Item Upgrade(LocalAuthority a, int gold) => tables.Items.Values.Where(i => i.Wearable && i.price <= gold && a.State.Count(i.id) == 0 && tables.Shops.Values.Any(s => s.sells.Contains(i.id)) && Worth(a, i)).OrderByDescending(i => (Value(a.State.Preview(i)) - Value(a.State.Stats)) / i.price).FirstOrDefault();

    private static string N(double v, int digits = 0) => v.ToString("F" + digits, CultureInfo.GetCultureInfo("pt-BR"));
    private static string Clock(double seconds) => $"{(int)(seconds / 60)} min {(int)(seconds % 60):00} s";

    [Test]
    public void GuerreiroProgrideAteONivel10ComOsCamposDoSul()
    {
        var text = new StringBuilder();
        var totals = new Dictionary<string, double>();
        foreach (var b in Builds)
        {
            int runs = b.Key == "Equilibrado" ? Careers : 10;
            Career[] all = Enumerable.Range(1, runs).Select(s => Play(b.Value, s)).ToArray();
            totals[b.Key] = all.Average(c => c.reached[10]);
            if (b.Key == "Equilibrado")
            {
                text.AppendLine("| Nível | Tempo no nível | Derrotas de monstros | Exp do nível | Presa mais comum | Dinheiro das vendas | Mortes | Vida | Ataque | Defesa |\n|---|---|---|---|---|---|---|---|---|---|");
                double last = 0;
                for (int l = 1; l < 10; l++)
                {
                    double spent = all.Average(c => c.reached[l + 1] - c.reached[l]);
                    Assert.Greater(spent, 20, "nivel " + l + " rapido demais");
                    Assert.Less(spent, 25 * 60, "nivel " + l + " lento demais");
                    last = spent;
                    text.AppendLine($"| {l} | {Clock(spent)} | {N(all.Average(c => c.kills[l]), 1)} | {tables.Classes["guerreiro"].growth.ExpToNext(l)} | {all.GroupBy(c => c.target[l]).OrderByDescending(g => g.Count()).First().Key} | {N(all.Average(c => c.earned[l]))} | {N(all.Average(c => c.deaths[l]), 2)} | {N(all.Average(c => c.stats[l].maxHp))} | {N(all.Average(c => c.stats[l].attack))} | {N(all.Average(c => c.stats[l].defense))} |");
                }
                text.AppendLine($"\nTempo total até o nível 10: {Clock(totals[b.Key])} (de {Clock(all.Min(c => c.reached[10]))} a {Clock(all.Max(c => c.reached[10]))}, {runs} carreiras). Vitórias: {N(all.Average(c => c.totalKills))}. Equipamentos que caíram: {N(all.Average(c => c.gearDrops), 1)}.\n\nCompras da carreira 1: {string.Join(", ", all[0].bought)}.\n");
                Assert.Less(all.Average(c => c.deaths.Sum()), 3, "morre demais");
            }
        }
        text.AppendLine("| Distribuição | Tempo até o nível 10 |\n|---|---|");
        foreach (var t in totals) text.AppendLine($"| {t.Key} | {Clock(t.Value)} |");
        Write("carreiras", text);
        Assert.Less(totals.Values.Max(), 3 * 3600, "nenhuma distribuicao pode travar o jogador");
        Assert.Less(totals["Equilibrado"], totals["Sem gastar"], "gastar pontos precisa compensar");
    }

    [Test]
    public void DificuldadeDosMonstrosPorNivel()
    {
        var text = new StringBuilder("| Nível | Equipamento | " + string.Join(" | ", monsters.Select(m => m.name + ": tempo / vida perdida / vitórias")) + " | Vitórias contra dois Espinhaços |\n|---|---|---|" + string.Concat(monsters.Select(m => "---|")) + "\n");
        foreach (int level in Marks)
        {
            foreach (bool geared in level == 1 ? new[] { false } : new[] { false, true })
            {
                LocalAuthority a = At(level, Builds["Equilibrado"], geared);
                Duel[] d = monsters.Select(m => Fight(a.State.Stats, m, 3)).ToArray();
                text.AppendLine($"| {level} | {(geared ? "melhor do nível" : "só espada de treino")} | " + string.Join(" | ", d.Select(x => $"{N(x.seconds, 1)} s / {N(100 * x.taken / a.State.Stats.maxHp)}% / {N(100 * x.wins)}%")) + $" | {N(100 * Fight(a.State.Stats, monsters[2], 3, 2).wins)}% |");
                Assert.Greater(d[0].wins, 0.97f, "sempre existe uma presa possivel, mesmo sem comprar nada");
            }
        }
        Write("duelos", text);
    }

    [Test]
    public void CadaAtributoAtivoMudaOResultadoDaLuta()
    {
        var text = new StringBuilder("| 10 pontos em (nível 5, espada de ferro) | Tempo contra Musgorra | Vida perdida para Espinhaço | Tempo contra Espinhaço |\n|---|---|---|---|\n");
        MonsterData moss = monsters.First(m => m.id == "mob_musgorra"), spine = monsters.First(m => m.id == "mob_espinhaco");
        Duel[] Row(string id)
        {
            var save = new CharacterSave { classId = "guerreiro", level = 5, classLevel = 5, weapon = "espada_ferro" };
            var a = new LocalAuthority(tables, save, () => new Dice(1));
            for (int i = 0; i < 10 && id != null; i++) a.Raise(id);
            Duel[] d = { Fight(a.State.Stats, moss, 5), Fight(a.State.Stats, spine, 5) };
            text.AppendLine($"| {(id == null ? "nada" : tables.Attributes.First(x => x.id == id).name)} | {N(d[0].seconds, 2)} s | {N(100 * d[1].taken / a.State.Stats.maxHp, 1)}% | {N(d[1].seconds, 2)} s |");
            return d.Append(new Duel { taken = d[1].taken / a.State.Stats.maxHp }).ToArray();
        }
        Duel[] none = Row(null), force = Row("forca"), agile = Row("agilidade"), vigor = Row("vigor"), sure = Row("precisao"), luck = Row("sorte");
        Write("atributos", text);
        Assert.Less(force[0].seconds, none[0].seconds * 0.9f);
        Assert.Less(agile[0].seconds, none[0].seconds * 0.95f);
        Assert.Less(agile[2].taken, none[2].taken * 0.95f);
        Assert.Less(vigor[2].taken, none[2].taken * 0.8f);
        Assert.Less(sure[1].seconds, none[1].seconds * 0.97f);
        Assert.Less(luck[0].seconds, none[0].seconds * 0.97f);
    }

    [Test]
    public void CrescimentoNovoComparadoAoDaEtapaAnterior()
    {
        var text = new StringBuilder("| Nível | Etapa anterior (vida / ataque / defesa / precisão / esquiva) | Guerreiro equilibrado, sem peças | Musgorra antes / agora | Espinhaço antes / agora (vida perdida) |\n|---|---|---|---|---|\n");
        foreach (int level in Marks)
        {
            Stats s = tables.Classes["guerreiro"].stats;
            int l = level - 1;
            var old = new Stats { maxHp = s.maxHp + 14 * l, attack = s.attack + 3 * l, defense = s.defense + l, accuracy = s.accuracy + l, evasion = s.evasion + l, critical = s.critical, interval = s.interval, range = s.range, regen = s.regen };
            Stats now = At(level, Builds["Equilibrado"], false).State.Stats;
            Duel a = Fight(old, monsters[1], 9), b = Fight(now, monsters[1], 9), c = Fight(old, monsters[2], 9), d = Fight(now, monsters[2], 9);
            string Show(Stats x) => $"{x.maxHp} / {x.attack} / {x.defense} / {x.accuracy} / {x.evasion}";
            text.AppendLine($"| {level} | {Show(old)} | {Show(now)} | {N(a.seconds, 1)} s / {N(b.seconds, 1)} s | {N(100 * c.taken / old.maxHp)}% / {N(100 * d.taken / now.maxHp)}% |");
            Assert.Less(Math.Abs(a.seconds - b.seconds), a.seconds * 0.25f, "nivel " + level + ": personagem antigo nao pode mudar muito de forca depois de gastar os pontos");
        }
        Write("comparacao", text);
    }

    private LocalAuthority At(int level, string[] build, bool geared)
    {
        var a = new LocalAuthority(tables, new CharacterSave { classId = "guerreiro", level = level, classLevel = level, weapon = "espada_treino", gold = 99999 }, () => new Dice(1));
        int turn = 0;
        Spend(a, build, ref turn);
        for (Item up; geared && (up = Upgrade(a, 99999)) != null;) { a.Buy(tables.Shops.Values.First(s => s.sells.Contains(up.id)).npc, up.id, 1); a.Wear(up.id); }
        return a;
    }

    /// <summary>Quanto dura ser Aprendiz, e se comecar por ele deixa o caminho ate o nivel 10 mais lento.</summary>
    [Test]
    public void RitmoDoAprendizAoGuerreiro()
    {
        string[] build = Builds["Equilibrado"], learn = Styles["Equilibrado"];
        Career[] path = Enumerable.Range(1, 10).Select(i => Play(build, i, learn)).ToArray(), before = Enumerable.Range(1, 10).Select(i => Play(build, i, learn, start: "guerreiro")).ToArray();
        var text = new StringBuilder("| Nível | Começando como Guerreiro (antes) | Começando como Aprendiz | Mortes antes / agora | Nível de classe ao chegar |\n|---|---|---|---|---|\n");
        for (int l = 2; l <= 10; l++)
        {
            int at = l;
            text.AppendLine($"| {l} | {Clock(before.Average(c => c.reached[at]))} | {Clock(path.Average(c => c.reached[at]))} | {N(before.Average(c => (float)c.deaths[at - 1]), 2)} / {N(path.Average(c => (float)c.deaths[at - 1]), 2)} | {(path.All(c => c.promotedAt < at) ? "Guerreiro" : path.All(c => c.promotedAt >= at) ? "Aprendiz" : "Aprendiz ou Guerreiro")} {N(path.Average(c => (float)c.studied[at]), 1)} |");
        }
        text.AppendLine($"\nTroca de classe: aos {Clock(path.Average(c => c.promoted))} em média (de {Clock(path.Min(c => c.promoted))} a {Clock(path.Max(c => c.promoted))}), no nível {path.Min(c => c.promotedAt)} a {path.Max(c => c.promotedAt)}.");
        Write("classe", text);
        Assert.IsTrue(path.All(c => c.promoted > 0f && c.promotedAt >= 4 && c.promotedAt <= 6));
        Assert.Less(path.Average(c => c.reached[10]), before.Average(c => c.reached[10]) * 1.25f, "o caminho novo nao pode virar castigo");
    }

    private static void Write(string name, StringBuilder text) => File.WriteAllText("Temp/balanceamento_" + name + ".md", text.ToString());
}
