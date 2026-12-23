using System.Collections;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Bando, saqueador e renascimento no mapa real.</summary>
public class MonsterRulesPlayTests
{
    private const string Spine = "mob_espinhaco", Sprout = "mob_brotolho";

    private static Combatant Hero => PlayerController.Body;

    [UnitySetUp]
    public IEnumerator Load()
    {
        TestSession.Begin();
        GameInput.Use(new FakeInput());
        Combatant.Dice = new Dice(8);
        Random.InitState(21);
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

    /// <summary>Deixa so estes monstros, parados, numa fila a partir de um lugar aberto da area deles.</summary>
    private static MonsterController[] Line(string id, params float[] offsets)
    {
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        MonsterController[] mine = MonsterController.All.Where(m => m.Data.id == id).Take(offsets.Length).ToArray();
        foreach (MonsterController o in MonsterController.All.Except(mine).ToArray()) o.gameObject.SetActive(false);
        Vector2 origin = WorldMap.Current.Data.ToWorld(46 * 32, 16 * 32);
        for (int i = 0; i < mine.Length; i++) { mine[i].Body.Mover.Stop(); mine[i].transform.position = origin + Vector2.right * offsets[i]; }
        return mine;
    }

    [UnityTest]
    public IEnumerator EspinhacoFeridoChamaSoOsVizinhos()
    {
        MonsterController[] pack = Line(Spine, 0f, 4f, 11f);
        Hero.transform.position = pack[0].Body.Position + Vector2.down * 9f + Vector2.left * 6f; // fora da visao de todos
        Hero.Mover.Stop();
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(pack.All(m => m.Target == null), "ninguem viu o heroi");
        pack[0].Body.Receive(Hero, new HitResult(true, false, 1, false));
        Assert.AreEqual(Hero, pack[0].Target);
        Assert.AreEqual(Hero, pack[1].Target, "o vizinho precisa atender");
        Assert.IsNull(pack[2].Target, "longe demais para ouvir");
        LogAssert.NoUnexpectedReceived();
        yield return null;
    }

    [UnityTest]
    public IEnumerator BrotolhoGuardaItemEsquecidoEDevolveAoCair()
    {
        // sem tirar do lugar: ele so recolhe o que esta perto de casa
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        MonsterController m = MonsterController.All.First(q => q.Data.id == Sprout && q.GetComponentInParent<MonsterArea>().areaId == "campina" && Enumerable.Range(-6, 13).All(i => !WorldMap.Current.IsBlocked(q.Body.Position + Vector2.right * i * 0.5f)));
        foreach (MonsterController o in MonsterController.All.Where(q => q != m).ToArray()) o.gameObject.SetActive(false);
        Hero.transform.position = m.Body.Position + Vector2.left * 3f;
        Hero.Mover.Stop();
        var drops = Progress.Authority.Defeat("mob_basatu").drops;
        for (int i = 0; drops.Count == 0 && i < 50; i++) drops = Progress.Authority.Defeat("mob_basatu").drops;
        LootDrop.Scatter(drops, m.Body.Position + Vector2.right * 2f);
        LootDrop[] fallen = LootDrop.All.ToArray();
        yield return new WaitForSeconds(LootDrop.HeroFirst - 1f);
        Assert.AreEqual(0, m.Bag.Count, "os primeiros segundos sao do jogador");
        yield return Until(() => m.Bag.Count == fallen.Length, 15f, "recolher");
        Assert.AreEqual(0, LootDrop.All.Count);
        m.DefeatedByHero();
        foreach (LootDrop l in fallen) Assert.Contains(l, LootDrop.All.ToArray(), "o item roubado precisa voltar ao chao");
        yield return new WaitForSeconds(0.5f);
        int had = Progress.Hero.Count(fallen[0].Item.id);
        string item = fallen[0].Item.id;
        fallen[0].Take();
        Assert.AreEqual(had + 1, Progress.Hero.Count(item), "e continua valendo");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator QuemRenasceTemUmSegundoDeProtecao()
    {
        MonsterController old = MonsterController.All.First(q => q.Data.id == Spine);
        Transform area = old.transform.parent;
        MonsterController[] known = area.GetComponentsInChildren<MonsterController>();
        old.DefeatedByHero();
        Time.timeScale = 4f;
        MonsterController born = null;
        for (float t = 0f; t < 25f && born == null; t += Time.deltaTime) { yield return null; born = area.GetComponentsInChildren<MonsterController>().FirstOrDefault(m => !known.Contains(m)); }
        Time.timeScale = 1f;
        Assert.IsNotNull(born, "nao renasceu");
        Hero.transform.position = born.Body.Position + Vector2.left;
        int full = Hero.Fighter.Hp;
        Assert.IsTrue(born.Body.Sheltered);
        Assert.IsFalse(Hero.TryStrike(born.Body), "ainda nao pode ser atacado");
        born.Body.Receive(Hero, new HitResult(true, false, 5, false));
        Assert.IsNull(born.Target);
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(full, Hero.Fighter.Hp);
        yield return Until(() => born.Target == Hero, 4f, "depois da protecao, volta a ser agressivo");
        Assert.AreEqual(1f, born.GetComponent<SpriteRenderer>().color.a, 0.01f);
        LogAssert.NoUnexpectedReceived();
    }
}
