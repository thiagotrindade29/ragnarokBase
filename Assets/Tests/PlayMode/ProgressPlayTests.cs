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

    private IEnumerator Click(Vector2 world) { input.Target = world; input.ClickDown = true; yield return null; input.ClickDown = false; }

    [UnityTest]
    public IEnumerator CadaMonstroDeixaSeusItensECliquePega([Values("mob_brotolho", "mob_musgorra", "mob_espinhaco")] string id)
    {
        yield return Open(Field);
        Calm();
        MonsterController m = MonsterController.All.First(q => q.Data.id == id);
        foreach (MonsterController o in MonsterController.All.Where(q => q != m).ToArray()) o.gameObject.SetActive(false);
        Hero.transform.position = m.Body.Position;
        m.DefeatedByHero();
        CollectionAssert.AreEquivalent(m.Data.loot.Select(l => l.item), LootDrop.All.Select(l => l.Item.id));
        yield return Until(() => m == null, 4f, "corpo sumir");
        while (LootDrop.All.Count > 0)
        {
            LootDrop next = LootDrop.All[0];
            int had = Progress.Hero.Count(next.Item.id);
            Assert.IsFalse(WorldMap.Current.IsBlocked(next.Position), "item fora de alcance");
            yield return new WaitForSeconds(0.6f);
            yield return Click(next.Position + Vector2.up * 0.25f);
            string item = next.Item.id;
            yield return Until(() => next == null, 5f, "pegar " + item);
            Assert.AreEqual(had + 1, Progress.Hero.Count(item));
        }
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
