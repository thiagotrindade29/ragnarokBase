using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Progressao jogada nas cenas reais.</summary>
public class ProgressPlayTests
{
    private class Lucky : IDice { public float Roll() => 0f; }

    private const string Field = "Campos_do_Sul", City = "Solverde_City";
    private FakeInput input;

    private static Combatant Hero => PlayerController.Body;

    [SetUp]
    public void Prepare() { TestSession.Begin(); input = new FakeInput(); GameInput.Use(input); Combatant.Dice = new Lucky(); Random.InitState(7); }

    [TearDown]
    public void Restore() { GameInput.Use(null); Combatant.Dice = new Dice(1); TestSession.End(); }

    private static IEnumerator Open(string scene) { yield return SceneManager.LoadSceneAsync(scene); yield return null; }

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado: " + what);
    }

    private static void Calm() { foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false; }

    [UnityTest]
    public IEnumerator VitoriasDaoExperienciaESubemDeNivel()
    {
        yield return Open(Field);
        Calm();
        Hero.Strike();
        MonsterController[] mobs = MonsterController.All.Where(m => m.Data.id == "mob_brotolho").Take(6).ToArray();
        mobs[0].DefeatedByHero();
        Assert.AreEqual(mobs[0].Data.exp, Progress.Hero.Exp);
        Assert.AreEqual(1, Progress.Hero.Level);
        int hp = Hero.Fighter.Stats.maxHp, attack = Hero.Fighter.Stats.attack;
        foreach (MonsterController m in mobs.Skip(1)) m.DefeatedByHero();
        Assert.AreEqual(2, Progress.Hero.Level);
        Assert.Greater(Hero.Fighter.Stats.maxHp, hp);
        Assert.Greater(Hero.Fighter.Stats.attack, attack);
        Assert.AreEqual(Hero.Fighter.Stats.maxHp, Hero.Fighter.Hp, "subir de nivel cura");
        GameObject column = Hero.transform.Find("Subida de nivel").gameObject;
        Assert.IsTrue(column.activeSelf, "efeito visivel");
        yield return Until(() => !column.activeSelf, 2f, "fim do efeito");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator ProgressoVoltaDepoisDeFecharEAbrir()
    {
        yield return Open(Field);
        Calm();
        foreach (MonsterController m in MonsterController.All.Where(m => m.Data.id == "mob_brotolho").Take(7).ToArray()) m.DefeatedByHero();
        Hero.Strike();
        int level = Progress.Hero.Level, exp = Progress.Hero.Exp, hp = Hero.Fighter.Hp;
        yield return Until(() => File.Exists(TestSession.SavePath), 4f, "gravacao automatica");
        Progress.Save();
        Progress.UseFile(TestSession.SavePath); // esquece a memoria, como ao reabrir o jogo
        yield return Open(City);
        Assert.AreEqual(level, Progress.Hero.Level);
        Assert.AreEqual(exp, Progress.Hero.Exp);
        Assert.That(Hero.Fighter.Hp, Is.InRange(hp, hp + 5));
        Assert.AreEqual(Progress.Hero.Stats.maxHp, Hero.Fighter.Stats.maxHp);
    }
}
