using System.Collections;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Stack = Solverde.Rules.Stack;

/// <summary>Minas de Solverde reais: passagem guardada, povoamento, emboscada, magias do Kargath e bau.</summary>
public class MinesPlayTests
{
    private const string Mines = "Minas_de_Solverde", Field = "Campos_do_Sul";
    private FakeInput input;

    private static Combatant Hero => PlayerController.Body;
    private static MobSkill Skill(MonsterController m, string id) => m.Data.skills.First(s => s.id == id);

    [SetUp]
    public void Begin()
    {
        TestSession.Begin();
        input = new FakeInput();
        GameInput.Use(input);
        Combatant.Dice = new Dice(8);
        Random.InitState(21);
    }

    [TearDown]
    public void Restore() { GameInput.Use(null); Combatant.Dice = new Dice(1); TestSession.End(); }

    private static IEnumerator Enter(string scene, int level)
    {
        var save = new CharacterSave { classId = "guerreiro", level = level, classLevel = level, gold = 500, weapon = "espada_larga", armor = "malha", shield = "guarda_folha", items = { new Stack { item = "minerio_ferro", count = 6 } } };
        new SaveFile(TestSession.SavePath).Write(JsonUtility.ToJson(save));
        Progress.UseFile(TestSession.SavePath);
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
    }

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado: " + what);
    }

    private IEnumerator Click(Vector2 at)
    {
        input.Target = at; input.ClickDown = true;
        yield return null;
        input.ClickDown = false;
    }

    /// <summary>So o monstro escolhido e o heroi, frente a frente.</summary>
    private static MonsterController Alone(string id, float gap, bool puppet)
    {
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        MonsterController m = CombatTestExtensions.Pick(id);
        foreach (MonsterController o in MonsterController.All.Where(q => q != m).ToArray()) o.gameObject.SetActive(false);
        m.Body.Mover.Stop();
        Hero.Mover.Stop();
        Hero.transform.position = Around(m.Body.Position, gap);
        m.enabled = !puppet;
        return m;
    }

    private static Vector2 Around(Vector2 c, float r) => Enumerable.Range(0, 16).Select(i => c + new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f)) * r).First(p => !WorldMap.Current.IsBlocked(p));

    [UnityTest]
    public IEnumerator PassagemRecusaNivelBaixoEAbreNoDez()
    {
        yield return Enter(Field, 9);
        MapExit gate = MapExit.All.First(e => e.scene == Mines);
        Assert.IsFalse(gate.Open);
        Hero.transform.position = gate.area.center + Vector2.down * 1.6f;
        yield return null;
        yield return Click(gate.area.center);
        yield return Until(() => gate.area.Contains(Hero.Position), 5f, "chegar na boca da mina");
        yield return new WaitForSeconds(0.5f);
        Assert.IsFalse(SceneTravel.Busy, "nivel 9 nao entra");
        Assert.AreEqual(Field, SceneManager.GetActiveScene().name);

        TestSession.Begin();
        yield return Enter(Field, 10);
        gate = MapExit.All.First(e => e.scene == Mines);
        Hero.transform.position = gate.area.center + Vector2.down * 1.6f;
        yield return null;
        yield return Click(gate.area.center);
        yield return Until(() => SceneManager.GetActiveScene().name == Mines && !SceneTravel.Busy, 10f, "entrar nas Minas");
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(Mines, SceneManager.GetActiveScene().name, "a chegada nao pode cair em cima da saida");
        Assert.IsFalse(WorldMap.Current.IsBlocked(Hero.Position));
        yield return Click(MapExit.All.Single().area.center);
        yield return Until(() => SceneManager.GetActiveScene().name == Field && !SceneTravel.Busy, 15f, "voltar aos Campos");
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(Field, SceneManager.GetActiveScene().name);
        Assert.IsFalse(WorldMap.Current.IsBlocked(Hero.Position));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator QuarentaMonstrosEUmChefeSoltosNoMapa()
    {
        yield return Enter(Mines, 12);
        yield return Until(() => MonsterController.All.Count == 41, 6f, "41 monstros");
        foreach (MonsterController m in MonsterController.All) Assert.IsFalse(WorldMap.Current.IsBlocked(m.Body.Position), m.Data.name + " preso na rocha");
        yield return new WaitForSeconds(2f);
        Assert.AreEqual(Hero.Fighter.Stats.maxHp, Hero.Fighter.Hp, "o acampamento e seguro");
        Assert.AreEqual(1, Object.FindObjectsByType<NpcController>().Length);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator SentinelaSoApareceDePerto()
    {
        yield return Enter(Mines, 14);
        yield return Until(() => MonsterController.All.Count == 41, 6f, "povoar");
        MonsterController m = Alone("mob_sentinela", 6f, false);
        yield return new WaitForSeconds(1f);
        Assert.IsTrue(m.Lurking, "de longe fica escondida");
        Assert.Less(m.GetComponent<SpriteRenderer>().color.a, 0.3f);
        Assert.IsNull(MonsterController.At(m.Body.Position + Vector2.up * 0.5f), "nao da para clicar no que nao se ve");
        Hero.Fighter.Apply(new Effect("foco", GameData.Load().Tables.Skills["foco"].ranks[0]));
        yield return Until(() => !m.Lurking, 1f, "o Foco revela");
        Assert.AreNotEqual(MonsterState.Chase, m.State, "revelar nao provoca");
        Hero.Fighter.Restore();
        Hero.transform.position = Around(m.Body.Position, 2.2f);
        yield return Until(() => m.Target == Hero && !m.Lurking, 3f, "emboscada");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator MarteloAcertaQuemFicaEErraQuemSaiDoCorredor()
    {
        yield return Enter(Mines, 17);
        yield return Until(() => MonsterController.All.Count == 41, 6f, "povoar");
        MonsterController m = Alone("mob_kargath", 2f, true);
        yield return null;
        int full = Hero.Fighter.Hp;
        m.Body.Channel(Skill(m, "martelo"), Hero);
        yield return new WaitForSeconds(0.35f);
        Vector2 away = Hero.Position - m.Body.Position, side = new Vector2(-away.y, away.x).normalized * 2.2f;
        yield return Click(WorldMap.Current.IsBlocked(Hero.Position + side) ? Hero.Position - side : Hero.Position + side);
        yield return Until(() => m.Body.Channeling == null, 3f, "martelo cair");
        yield return null;
        Assert.AreEqual(full, Hero.Fighter.Hp, "saiu do corredor e levou mesmo assim");
        Assert.IsFalse(Hero.Fighter.Stunned);

        yield return new WaitForSeconds(1f);
        Hero.Mover.Stop();
        Hero.transform.position = Around(m.Body.Position, 2f);
        full = Hero.Fighter.Hp;
        m.Body.Channel(Skill(m, "martelo"), Hero);
        yield return Until(() => m.Body.Channeling == null, 3f, "segundo martelo");
        yield return null;
        Assert.Less(Hero.Fighter.Hp, full * 0.75f);
        Assert.IsTrue(Hero.Fighter.Stunned, "quem fica parado atordoa");
        Vector2 stuck = Hero.Position;
        yield return Click(Around(Hero.Position, 2f));
        yield return new WaitForSeconds(0.6f);
        Assert.Less(Vector2.Distance(stuck, Hero.Position), 0.1f, "atordoado nao anda");
        yield return Until(() => !Hero.Fighter.Stunned, 2f, "passar");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator SobrecargaPuxaEChamadoTrazDoisMorcegosQueVaoEmbora()
    {
        yield return Enter(Mines, 17);
        yield return Until(() => MonsterController.All.Count == 41, 6f, "povoar");
        MonsterController m = Alone("mob_kargath", 4f, true);
        yield return null;
        float gap = Vector2.Distance(Hero.Position, m.Body.Position);
        m.Body.Channel(Skill(m, "sobrecarga"), Hero);
        yield return Until(() => m.Body.Channeling == null, 3f, "sobrecarga");
        yield return new WaitForSeconds(0.5f);
        Assert.Less(Vector2.Distance(Hero.Position, m.Body.Position), gap - 1f, "puxou");
        Assert.AreEqual(1.3f, m.Body.Fighter.Armor, 0.01f);
        m.enabled = true;
        m.Body.Receive(Hero, Hero.Fighter.Blast(m.Body.Fighter, Combatant.Dice, 1f)); // a luta precisa ter comecado
        m.Body.Channel(Skill(m, "chamado"), Hero);
        yield return Until(() => MonsterController.All.Count(q => q.Data.id == "mob_morcego" && q.gameObject.activeInHierarchy) == 2, 4f, "dois morcegos");
        Vector2 arena = Hero.Position;
        Hero.Mover.Stop();
        Hero.transform.position = MapExit.All.Single().area.center + Vector2.down * 3f; // fugiu da luta
        yield return Until(() => MonsterController.All.Count(q => q.Data.id == "mob_morcego" && !q.Body.Dead) == 0, 20f, "reforcos irem embora com a luta desfeita");
        Hero.transform.position = arena;
        m.DefeatedByHero();
        Assert.IsTrue(Progress.Hero.Slew("mob_kargath"));
        LogAssert.NoUnexpectedReceived();
    }
}
