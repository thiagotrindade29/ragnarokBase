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
        var save = new CharacterSave { level = 9, gold = 100, weapon = "espada_aco", armor = "malha", boots = "botas_trilha", items = { new Stack { item = "pocao", count = 3 } } };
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
            Assert.Greater(Vector2.Distance(box.center, MapExit.All[0].area.center), 60f, a.areaId + " perto da saida");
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
}
