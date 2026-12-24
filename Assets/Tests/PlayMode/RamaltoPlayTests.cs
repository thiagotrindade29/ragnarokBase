using System.Collections;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Stack = Solverde.Rules.Stack;

/// <summary>Ramalto nos Campos do Sul reais, com um Guerreiro de nivel 9 bem equipado.</summary>
public class RamaltoPlayTests
{
    private const string Ramalto = "mob_ramalto";
    private FakeInput input;

    private static Combatant Hero => PlayerController.Body;
    private static MonsterController[] Herd => MonsterController.All.Where(m => m.Data.id == Ramalto).ToArray();

    [UnitySetUp]
    public IEnumerator Load()
    {
        TestSession.Begin();
        input = new FakeInput();
        GameInput.Use(input);
        Combatant.Dice = new Dice(8);
        Random.InitState(21);
        var save = new CharacterSave { classId = "guerreiro", level = 9, classLevel = 9, gold = 100, weapon = "espada_aco", armor = "malha", boots = "botas_trilha", items = { new Stack { item = "pocao", count = 3 } } };
        new SaveFile(TestSession.SavePath).Write(JsonUtility.ToJson(save));
        Progress.UseFile(TestSession.SavePath);
        for (int i = 0; Progress.Hero.Points > 0 && i < 60; i++) Progress.Authority.Raise(new[] { "forca", "vigor", "agilidade" }[i % 3]);
        yield return SceneManager.LoadSceneAsync("Campos_do_Sul");
        yield return null;
    }

    [TearDown]
    public void Restore() { GameInput.Use(null); Combatant.Dice = new Dice(1); TestSession.End(); }

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado: " + what);
    }

    [UnityTest]
    public IEnumerator PastaLongeDaSaidaEDosOutrosTerritorios()
    {
        yield return Until(() => Herd.Length == 1, 5f, "um chefe");
        MonsterArea[] areas = Object.FindObjectsByType<MonsterArea>();
        foreach (MonsterArea a in areas.Where(a => a.monsterId == Ramalto))
        {
            Bounds box = a.GetComponent<BoxCollider2D>().bounds;
            Assert.Greater(Vector2.Distance(box.center, MapExit.All.First(e => e.scene == "Solverde_City").area.center), 60f, a.areaId + " perto da saida");
            foreach (MonsterArea o in areas.Where(o => o != a)) Assert.IsFalse(box.Intersects(o.GetComponent<BoxCollider2D>().bounds), a.areaId + " sobre " + o.areaId);
        }
        foreach (MonsterController m in Herd) Assert.IsFalse(WorldMap.Current.IsBlocked(m.Body.Position), "preso no cenario");
        LogAssert.NoUnexpectedReceived();
    }

    /// <summary>Nao liga para quem passa; provocado, revida. Derrotado, continua ausente mesmo se o jogador sair e voltar.</summary>
    [UnityTest]
    public IEnumerator SoLutaSeForAtacado()
    {
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        MonsterController m = CombatTestExtensions.Pick(Ramalto);
        foreach (MonsterController o in MonsterController.All.Where(q => q != m).ToArray()) o.gameObject.SetActive(false);
        m.Body.Mover.Stop();
        Hero.Mover.Stop();
        Vector2 spot = Enumerable.Range(0, 16).Select(i => m.Body.Position + new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f)) * 1.4f).First(p => !WorldMap.Current.IsBlocked(p));
        Hero.transform.position = spot;
        int full = Hero.Fighter.Hp;
        yield return new WaitForSeconds(3f);
        Assert.AreEqual(full, Hero.Fighter.Hp, "atacou sem ser provocado");

        input.Target = m.Body.Position + Vector2.up * 0.6f;
        input.ClickDown = true;
        yield return null;
        input.ClickDown = false;
        yield return Until(() => Hero.Fighter.Hp < full, 15f, "revidar com a chifrada");
        Assert.AreEqual(MonsterState.Attack, m.State);
        Assert.AreEqual(Hero, m.Target);
        m.DefeatedByHero();
        yield return Until(() => m == null, 4f, "corpo sumir");
        yield return SceneManager.LoadSceneAsync("Campos_do_Sul");
        yield return new WaitForSeconds(2f);
        Assert.AreEqual(0, Herd.Length, "sair e entrar no mapa nao traz o chefe de volta");
        LogAssert.NoUnexpectedReceived();
    }

    /// <summary>So o chefe e o heroi, frente a frente. O chefe fica sem vontade propria quando a prova escolhe a magia.</summary>
    private static MonsterController Alone(bool puppet)
    {
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        MonsterController m = CombatTestExtensions.Pick(Ramalto);
        foreach (MonsterController o in MonsterController.All.Where(q => q != m).ToArray()) o.gameObject.SetActive(false);
        m.Body.Mover.Stop();
        Hero.Mover.Stop();
        Hero.transform.position = Ring(m.Body.Position, 1.4f);
        m.enabled = !puppet;
        return m;
    }

    private static Vector2 Ring(Vector2 center, float radius) => Enumerable.Range(0, 16).Select(i => center + new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f)) * radius).First(p => !WorldMap.Current.IsBlocked(p));
    private static MobSkill Skill(MonsterController m, string id) => m.Data.skills.First(s => s.id == id);
    private static SpriteRenderer Warning => Object.FindObjectsByType<SpriteRenderer>().FirstOrDefault(r => r.name.StartsWith("Efeito aviso"));

    /// <summary>A area aparece antes, quem sai andando nao leva nada e quem fica leva o golpe pesado.</summary>
    [UnityTest]
    public IEnumerator PisadaAvisaEDaParaDesviar()
    {
        MonsterController m = Alone(true);
        yield return null;
        int full = Hero.Fighter.Hp;
        m.Body.Channel(Skill(m, "raizes"), Hero);
        yield return new WaitForSeconds(0.4f); // tempo de reagir
        Assert.IsNotNull(Warning, "sem aviso no chao");
        Assert.AreEqual(full, Hero.Fighter.Hp, "o aviso nao machuca");
        input.Target = Ring(m.Body.Position, 3.6f);
        input.ClickDown = true;
        yield return null;
        input.ClickDown = false;
        yield return Until(() => m.Body.Channeling == null, 3f, "pisada sair");
        yield return null;
        Assert.AreEqual(full, Hero.Fighter.Hp, "saiu a pe e mesmo assim levou");
        Assert.IsNull(Warning, "aviso ficou no chao");

        yield return new WaitForSeconds(1f);
        Hero.Mover.Stop();
        Hero.transform.position = Ring(m.Body.Position, 1.4f);
        m.Body.Channel(Skill(m, "raizes"), Hero);
        yield return Until(() => m.Body.Channeling == null, 3f, "segunda pisada");
        yield return null;
        Assert.Less(Hero.Fighter.Hp, full - full * 0.2f, "quem fica parado sente");
        LogAssert.NoUnexpectedReceived();
    }

    /// <summary>A nuvem cai onde o heroi estava, envenena, passa sozinha e nao derruba. Chefe derrotado no meio do preparo nao solta nada.</summary>
    [UnityTest]
    public IEnumerator EsporosEnvenenamEChefeCaidoNaoConjura()
    {
        MonsterController m = Alone(true);
        yield return null;
        m.Body.Channel(Skill(m, "esporos"), Hero);
        yield return Until(() => Hero.Fighter.Effects.Any(e => e.Drain > 0f), 3f, "veneno");
        int before = Hero.Fighter.Hp;
        yield return new WaitForSeconds(2.3f);
        Assert.AreEqual(before - Mathf.RoundToInt(Hero.Fighter.Stats.maxHp * 0.04f), Hero.Fighter.Hp, "uma dose a cada 2 segundos");
        yield return Until(() => Hero.Fighter.Effects.Count == 0, 7f, "veneno passar");
        Assert.IsFalse(Hero.Dead);

        before = Hero.Fighter.Hp;
        m.Body.Channel(Skill(m, "raizes"), Hero);
        yield return new WaitForSeconds(0.5f);
        m.DefeatedByHero();
        yield return new WaitForSeconds(1.5f);
        Assert.GreaterOrEqual(Hero.Fighter.Hp, before, "magia de um chefe derrotado");
        Assert.IsNull(Warning);
        LogAssert.NoUnexpectedReceived();
    }

    /// <summary>Sozinho, em luta de verdade, ele escolhe magias; na metade da vida, enfurece uma vez so. Se a luta acaba, esquece tudo.</summary>
    [UnityTest]
    public IEnumerator ChefeUsaMagiasEEnfureceNaMetadeDaVida()
    {
        MonsterController m = Alone(false);
        var cast = new System.Collections.Generic.List<string>();
        void Note(Combatant who, MobSkill s, Vector2 at) => cast.Add(s.id);
        Combatant.AnyChannel += Note;
        try
        {
            yield return null;
            m.Body.Receive(Hero, Hero.Fighter.Blast(m.Body.Fighter, Combatant.Dice, 1f));
            for (float t = 0f; t < 45f && !cast.Any(c => c != "furia"); t += Time.deltaTime) { Hero.Fighter.Restore(); yield return null; }
            Assert.IsTrue(cast.Any(c => c != "furia"), "45 segundos sem magia");
            Assert.IsFalse(cast.Contains("furia"), "cedo demais");
            var giant = new Fighter(new Stats { maxHp = 10, attack = 1500, interval = 1f });
            m.Body.Receive(Hero, giant.Blast(m.Body.Fighter, Combatant.Dice, 1f));
            for (float t = 0f; t < 8f && m.Body.Fighter.Effects.Count == 0; t += Time.deltaTime) { Hero.Fighter.Restore(); yield return null; }
            Assert.AreEqual(1, cast.Count(c => c == "furia"));
            Assert.Greater(m.Body.Fighter.Effects[0].Haste, 0f);
            yield return null;
            yield return null;
            Assert.Less(m.GetComponent<SpriteRenderer>().color.g, 0.9f, "corpo avermelhado");
            Hero.Mover.Stop();
            Hero.transform.position = MapExit.All.First(e => e.scene == "Solverde_City").area.center + Vector2.up * 4f; // o heroi foi embora
            yield return Until(() => m.Body.Fighter.Hp == m.Body.Fighter.Stats.maxHp, 20f, "voltar para casa e se recompor");
            Assert.AreEqual(0, m.Body.Fighter.Effects.Count, "a furia acaba com a luta");
        }
        finally { Combatant.AnyChannel -= Note; }
        LogAssert.NoUnexpectedReceived();
    }
}
