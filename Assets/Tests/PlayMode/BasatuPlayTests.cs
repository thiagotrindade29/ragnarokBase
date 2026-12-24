using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Stack = Solverde.Rules.Stack;

/// <summary>Basatu nos Campos do Sul reais, com um Guerreiro de nivel 7 e o equipamento que ele costuma ter comprado.</summary>
public class BasatuPlayTests
{
    private const string Field = "Campos_do_Sul", City = "Solverde_City", Basatu = "mob_basatu";
    private FakeInput input;

    private static Combatant Hero => PlayerController.Body;

    [UnitySetUp]
    public IEnumerator Load()
    {
        TestSession.Begin();
        input = new FakeInput();
        GameInput.Use(input);
        Combatant.Dice = new Dice(8);
        Random.InitState(21);
        var save = new CharacterSave { classId = "guerreiro", level = 7, classLevel = 7, gold = 100, weapon = "espada_ferro", armor = "colete", boots = "botas_trilha", items = { new Stack { item = "pocao", count = 3 } } };
        new SaveFile(TestSession.SavePath).Write(JsonUtility.ToJson(save));
        Progress.UseFile(TestSession.SavePath);
        for (int i = 0; Progress.Hero.Points > 0 && i < 60; i++) Progress.Authority.Raise(new[] { "forca", "vigor", "agilidade" }[i % 3]);
        yield return SceneManager.LoadSceneAsync(Field);
        yield return null;
    }

    [TearDown]
    public void Restore() { Time.timeScale = 1f; GameInput.Use(null); Combatant.Dice = new Dice(1); TestSession.End(); }

    private IEnumerator Click(Vector2 world) { input.Target = world; input.ClickDown = true; yield return null; input.ClickDown = false; }

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado: " + what);
    }

    private static MonsterController[] Guards => MonsterController.All.Where(m => m.Data.id == Basatu).ToArray();

    /// <summary>Um ponto livre a esta distancia, com caminho aberto ate o monstro.</summary>
    private static Vector2 Near(MonsterController m, float distance)
    {
        for (int i = 0; i < 16; i++)
        {
            Vector2 dir = new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f));
            if (Enumerable.Range(1, 12).All(s => !WorldMap.Current.IsBlocked(m.Body.Position + dir * (distance * s / 12f)))) return m.Body.Position + dir * distance;
        }
        Assert.Fail("sem espaco livre em volta do Basatu");
        return default;
    }

    private static MonsterController Alone(float distance)
    {
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        MonsterController m = CombatTestExtensions.Pick(Basatu);
        foreach (MonsterController o in MonsterController.All.Where(q => q != m).ToArray()) o.gameObject.SetActive(false);
        m.Body.Mover.Stop();
        Hero.Mover.Stop();
        Hero.transform.position = Near(m, distance);
        return m;
    }

    [UnityTest]
    public IEnumerator CadaUmGuardaUmTerritorioLongeDaSaida()
    {
        yield return Until(() => Guards.Length == 4, 5f, "quatro Basatus");
        MonsterArea[] areas = Object.FindObjectsByType<MonsterArea>().Where(a => a.monsterId == Basatu).ToArray();
        Assert.AreEqual(4, areas.Length);
        foreach (MonsterArea a in areas)
        {
            Assert.AreEqual(1, a.maxAlive, a.areaId);
            Bounds box = a.GetComponent<BoxCollider2D>().bounds;
            Assert.Greater(Vector2.Distance(box.center, MapExit.All.First(e => e.scene == "Solverde_City").area.center), 15f, a.areaId + " perto da saida");
            foreach (MonsterArea o in Object.FindObjectsByType<MonsterArea>().Where(o => o != a)) Assert.IsFalse(box.Intersects(o.GetComponent<BoxCollider2D>().bounds), a.areaId + " sobre " + o.areaId);
        }
        foreach (MonsterController m in MonsterController.All)
            foreach (MonsterController o in MonsterController.All)
                if (m != o) Assert.Greater(Vector2.Distance(m.Body.Position, o.Body.Position), 0.9f, m.Data.name + " em cima de " + o.Data.name);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator SoAtacaQuemEntraNoTerritorioEVoltaParaCasaInteiro()
    {
        MonsterController m = Alone(4.6f);
        Vector2 home = m.Body.Position;
        int full = Hero.Fighter.Hp;
        for (float t = 0f; t < 3f; t += Time.deltaTime) { m.Body.Mover.Stop(); yield return null; }
        Assert.AreEqual(full, Hero.Fighter.Hp, "atacou de longe");
        Hero.transform.position = Near(m, 2.2f);
        yield return Until(() => Hero.Fighter.Hp < full, 8f, "defender o territorio");
        Hero.TryStrike(m.Body);
        yield return Until(() => m.Body.Fighter.Hp < m.Data.stats.maxHp, 6f, "levar um golpe");
        Hero.transform.position = WorldMap.Current.Data.ToWorld(WorldMap.Current.Data.spawnX, WorldMap.Current.Data.spawnY);
        yield return Until(() => m.Body.Fighter.Hp == m.Data.stats.maxHp && Vector2.Distance(m.Body.Position, home) < 3.6f, 12f, "voltar e se recuperar");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator DerrotadoDaExperienciaEFragmentoQueODornCompra()
    {
        MonsterController m = Alone(2.4f);
        Combatant.Dice = new Always(0.04f); // tudo cai
        int exp = Progress.Hero.Exp;
        yield return Click(m.Body.Position + Vector2.up * 0.5f);
        yield return Until(() => m.Body.Dead, 25f, "vencer o Basatu");
        Assert.AreEqual(exp + m.Data.exp, Progress.Hero.Exp);
        yield return Until(() => m == null, 4f, "corpo sumir");
        while (LootDrop.All.Count > 0)
        {
            LootDrop next = LootDrop.All[0];
            yield return Click(next.Position);
            yield return Until(() => next == null, 5f, "pegar " + next.Item.name);
        }
        Assert.AreEqual(1, Progress.Hero.Count("basalto"));
        Assert.AreEqual(1, Progress.Hero.Count("nucleo"));
        yield return SceneManager.LoadSceneAsync(City);
        yield return null;
        Shop dorn = Progress.Data.Tables.Shops["Ferreiro Dorn"];
        Item shard = Progress.Data.Tables.Items["basalto"], core = Progress.Data.Tables.Items["nucleo"];
        int gold = Progress.Hero.Gold;
        Progress.Sell(dorn, shard, 1);
        Assert.AreEqual(gold + 25, Progress.Hero.Gold);
        Progress.Sell(dorn, core, 1);
        Assert.AreEqual(gold + 135, Progress.Hero.Gold);
        Assert.AreEqual(0, Progress.Hero.Count("basalto"));
        LogAssert.NoUnexpectedReceived();
    }

    private class Always : IDice { private readonly float value; public Always(float v) => value = v; public float Roll() => value; }

    /// <summary>Caca por cliques durante dois minutos de jogo (o relatorio usou quatro). O resultado vai para o relatorio de balanceamento.</summary>
    [UnityTest, Timeout(180000)]
    public IEnumerator CacaRealNoNivel7([Values("mob_basatu", "mob_espinhaco")] string id)
    {
        Hero.transform.position = Near(CombatTestExtensions.Pick(id), 3f);
        input.Target = Hero.Position;
        float start = Time.time, next = 0f;
        int kills = 0, fallen = 0, taken = 0, hp = Hero.Fighter.Hp, first = Progress.Hero.Level, need = Progress.Hero.ExpToNext;
        var seen = new System.Collections.Generic.HashSet<MonsterController>();
        void Count(Combatant victim, HitResult hit) { if (victim == Hero && hit.Landed) taken += hit.Damage; }
        Combatant.AnyStruck += Count;
        Time.timeScale = 4f;
        while (Time.time - start < 120f && !Hero.Dead)
        {
            foreach (MonsterController m in MonsterController.All) if (m.Body.Dead && seen.Add(m) && m.Data.id == id) kills++;
            bool hunted = MonsterController.All.Any(m => !m.Body.Dead && m.Data.Has(MonsterTraits.Aggressive) && Vector2.Distance(m.Body.Position, Hero.Position) < 2.6f);
            if (Time.time > next && (hunted || Hero.Fighter.Hp > Hero.Fighter.Stats.maxHp * 0.7f))
            {
                next = Time.time + 0.6f;
                LootDrop drop = LootDrop.All.OrderBy(l => Vector2.Distance(l.Position, Hero.Position)).FirstOrDefault();
                MonsterController prey = MonsterController.All.Where(m => !m.Body.Dead && (hunted ? m.Data.Has(MonsterTraits.Aggressive) : m.Data.id == id)).OrderBy(m => Vector2.Distance(m.Body.Position, Hero.Position)).FirstOrDefault();
                if (!hunted && drop != null && Vector2.Distance(drop.Position, Hero.Position) < 6f) yield return Click(drop.Position);
                else if (prey != null) yield return Click(prey.Body.Position + Vector2.up * 0.4f);
            }
            yield return null;
        }
        Combatant.AnyStruck -= Count;
        if (Hero.Dead) fallen++;
        float minutes = (Time.time - start) / 60f;
        int exp = Progress.Hero.Exp + (Progress.Hero.Level > first ? need : 0);
        if (Application.isEditor) File.WriteAllText($"Temp/balanceamento_cena7_{id}.md", $"{id}: {minutes:0.0} min; vitorias {kills}; exp/min {exp / minutes:0}; dano/min {taken / minutes:0}; vida {Hero.Fighter.Stats.maxHp}; ataque {Hero.Fighter.Stats.attack}; defesa {Hero.Fighter.Stats.defense}; quedas {fallen}; itens {string.Join(", ", Progress.Hero.Items.Select(i => i.item + " x" + i.count))}");
        Assert.AreEqual(0, fallen, "caiu cacando com o equipamento comum do nivel");
        Assert.Greater(kills, 3);
    }
}
