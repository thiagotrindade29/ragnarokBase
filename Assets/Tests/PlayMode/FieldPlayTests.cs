using System.Collections;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Joga os Campos do Sul: combate por clique, morte, retorno e passagem entre mapas.</summary>
public class FieldPlayTests
{
    /// <summary>Sempre acerta, sem critico e com dano medio.</summary>
    private class Steady : IDice { public float Roll() => 0.5f; }

    private const string Field = "Campos_do_Sul";
    private FakeInput input;

    private static Combatant Hero => PlayerController.Body;
    private static Hud Overlay => Hud.Current;

    [UnitySetUp]
    public IEnumerator Load()
    {
        TestSession.Begin();
        CharacterSave hero = Progress.Data.NewCharacter(); // os numeros destes testes sao os do Guerreiro
        hero.classId = "guerreiro";
        new SaveFile(TestSession.SavePath).Write(JsonUtility.ToJson(hero));
        Progress.UseFile(TestSession.SavePath);
        input = new FakeInput();
        GameInput.Use(input);
        Combatant.Dice = new Steady();
        Random.InitState(7);
        yield return SceneManager.LoadSceneAsync(Field);
        yield return null;
    }

    [TearDown]
    public void Restore() { GameInput.Use(null); Combatant.Dice = new Dice(1); TestSession.End(); }

    private IEnumerator Click(Vector2 world)
    {
        input.Target = world;
        input.ClickDown = true;
        yield return null;
        input.ClickDown = false;
    }

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado: " + what);
    }

    /// <summary>Deixa so um monstro no mapa e coloca o heroi a uma distancia livre dele.</summary>
    private static MonsterController Isolate(string id, float distance)
    {
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        MonsterController chosen = null;
        Vector2 stand = default;
        foreach (MonsterController m in MonsterController.All.Where(q => q.Data.id == id))
        {
            for (int i = 0; i < 16 && chosen == null; i++)
            {
                float a = i * Mathf.PI / 8f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), p = m.Body.Position + dir * distance;
                bool open = Enumerable.Range(1, 12).All(s => !WorldMap.Current.IsBlocked(m.Body.Position + dir * (distance * s / 12f)));
                if (open) { chosen = m; stand = p; }
            }
        }
        Assert.IsNotNull(chosen, "nenhum " + id + " com espaco livre");
        foreach (MonsterController m in MonsterController.All.Where(q => q != chosen).ToArray()) m.gameObject.SetActive(false);
        chosen.Body.Mover.Stop();
        Hero.Mover.Stop();
        Hero.transform.position = stand;
        return chosen;
    }

    private IEnumerator ClickMonster(MonsterController m)
    {
        yield return Click(m.Body.Position + Vector2.up * 0.5f);
        Assert.AreEqual(m.Body, Hero.GetComponent<PlayerController>().Foe, "o clique nao escolheu o monstro");
    }

    /// <summary>O corpo cresceu na tela; alcance, velocidade e atributos continuam os da tabela.</summary>
    [UnityTest]
    public IEnumerator TamanhoMaiorNaoMudaAsRegrasDoCombate()
    {
        yield return Until(() => MonsterController.All.Count > 0, 5f, "monstros");
        CombatData table = CombatData.Load();
        foreach (MonsterController m in MonsterController.All)
        {
            MonsterData original = table.Monster(m.Data.id);
            Assert.AreEqual(original.height * CharacterAnimator.Scale, m.Body.Height, 0.001f, m.Data.name);
            Assert.AreEqual(original.stats.range, m.Body.Fighter.Stats.range, m.Data.name);
            Assert.AreEqual(original.speed, m.Data.speed, m.Data.name);
            Assert.AreEqual(original.stats.maxHp, m.Body.Fighter.Stats.maxHp, m.Data.name);
        }
    }

    [UnityTest]
    public IEnumerator CampoNasceComMonstrosEmLugarLivre()
    {
        int expected = WorldMap.Current.Data.zones.Sum(z => z.max);
        yield return Until(() => MonsterController.All.Count == expected, 5f, "populacao completa");
        foreach (MonsterController m in MonsterController.All) Assert.IsFalse(WorldMap.Current.IsBlocked(m.Body.Position), m.Data.name);
        Assert.AreEqual(5, MonsterController.All.Select(m => m.Data.id).Distinct().Count());
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator CliquePersegueAtacaEDerrota([Values("mob_brotolho", "mob_musgorra", "mob_espinhaco")] string id)
    {
        MonsterController m = Isolate(id, 3f);
        yield return new WaitForSeconds(1.2f);
        int blows = 0, last = m.Body.Fighter.Hp;
        void Count(Combatant victim, HitResult hit) { if (victim == m.Body && hit.Landed) blows++; }
        Combatant.AnyStruck += Count;
        yield return ClickMonster(m);
        yield return Until(() => m.Body.Dead, 25f, "derrotar " + id);
        Combatant.AnyStruck -= Count;
        Assert.AreEqual(Mathf.CeilToInt((float)last / (18 - m.Data.stats.defense)), blows, "golpes necessarios");
        Assert.IsFalse(Hero.Dead);
        Assert.Less(Hero.Fighter.Hp, Hero.Fighter.Stats.maxHp, "o monstro tambem precisa golpear");
        yield return Until(() => m == null, 4f, "corpo desaparecer");
        Assert.IsNull(Hero.GetComponent<PlayerController>().Foe);
    }

    [UnityTest]
    public IEnumerator PassivoNaoAtacaSozinhoEAgressivoSim()
    {
        MonsterController calm = Isolate("mob_brotolho", 1.5f);
        yield return new WaitForSeconds(3f);
        Assert.AreEqual(120, Hero.Fighter.Hp);
        Assert.AreEqual(calm.Data.stats.maxHp, calm.Body.Fighter.Hp);
        yield return SceneManager.LoadSceneAsync(Field);
        yield return null;
        Isolate("mob_espinhaco", 3.5f);
        yield return Until(() => Hero.Fighter.Hp < 120, 6f, "ataque do Espinhaco");
    }

    [UnityTest]
    public IEnumerator ClicarNoChaoInterrompeOAtaque()
    {
        MonsterController m = Isolate("mob_musgorra", 2.5f);
        yield return new WaitForSeconds(1.2f);
        yield return ClickMonster(m);
        yield return Until(() => m.Body.Fighter.Hp < m.Data.stats.maxHp, 8f, "primeiro golpe");
        Vector2 away = Hero.Position + (Hero.Position - m.Body.Position).normalized * 2f;
        yield return Click(away);
        int hp = m.Body.Fighter.Hp;
        Assert.IsNull(Hero.GetComponent<PlayerController>().Foe);
        yield return Until(() => Hero.Mover.IsMoving, 1f, "andar depois do golpe");
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(hp, m.Body.Fighter.Hp);
    }

    [UnityTest]
    public IEnumerator MonstrosNaoFicamEmpilhados()
    {
        MonsterController a = Isolate("mob_espinhaco", 3f);
        MonsterController b = Object.FindObjectsByType<MonsterController>(FindObjectsInactive.Include).First(q => q != a && q.Data.id == "mob_espinhaco");
        b.gameObject.SetActive(true);
        b.transform.position = a.transform.position;
        yield return Until(() => Hero.Fighter.Hp < 120, 8f, "ataque da dupla");
        yield return new WaitForSeconds(1f);
        Assert.Greater(Vector2.Distance(a.Body.Position, b.Body.Position), 0.7f);
    }

    [UnityTest]
    public IEnumerator DerrotadoRenasceNaArea()
    {
        MonsterController m = MonsterController.All.First(q => q.Data.id == "mob_brotolho");
        int before = MonsterController.All.Count(q => q.Data.id == "mob_brotolho" && q.transform.parent == m.transform.parent);
        Transform area = m.transform.parent;
        while (!m.Body.Dead) m.Body.Strike();
        yield return new WaitForSeconds(3f);
        Assert.AreEqual(before - 1, area.GetComponentsInChildren<MonsterController>().Length);
        yield return Until(() => area.GetComponentsInChildren<MonsterController>().Length == before, 12f, "retorno");
    }

    [UnityTest]
    public IEnumerator QuedaDoJogadorLevaDeVoltaACidade()
    {
        MonsterController m = Isolate("mob_espinhaco", 2.5f);
        yield return Until(() => Hero.Dead, 40f, "cair em combate");
        yield return Until(() => Overlay.ShowDefeat, 3f, "aviso de queda");
        Assert.IsTrue(Hero.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Death"));
        yield return new WaitForSeconds(2.5f);
        Assert.IsTrue(Hero.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Death"), "precisa continuar caido");
        yield return Click(Hero.Position);
        yield return Until(() => SceneManager.GetActiveScene().name == SceneTravel.City, 10f, "voltar a cidade");
        yield return null;
        Assert.AreEqual(120, Hero.Fighter.Hp);
        Assert.That(Vector2.Distance(Hero.Position, WorldMap.Current.Data.ToWorld(WorldMap.Current.Data.spawnX, WorldMap.Current.Data.spawnY)), Is.LessThan(0.05f));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator PassagemEntreMapasGuardaAVida()
    {
        Isolate("mob_brotolho", 2f);
        Hero.transform.position = WorldMap.Current.Data.ToWorld(WorldMap.Current.Data.spawnX, WorldMap.Current.Data.spawnY);
        Hero.Strike();
        int hp = Hero.Fighter.Hp;
        Assert.Less(hp, 120);
        yield return new WaitForSeconds(1.2f);
        yield return Click(MapExit.All.First(e => e.scene == "Solverde_City").area.center);
        yield return Until(() => SceneManager.GetActiveScene().name == SceneTravel.City, 10f, "entrar na cidade");
        yield return null;
        Assert.That(Hero.Fighter.Hp, Is.InRange(hp, hp + 5));
        Assert.Less(Hero.Position.y, -0.9f * WorldMap.Current.Data.height, "chega pela porta do sul");
        Assert.IsFalse(WorldMap.Current.IsBlocked(Hero.Position));
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(SceneTravel.City, SceneManager.GetActiveScene().name, "nao pode voltar sozinho");
        yield return Click(MapExit.All[0].area.center);
        yield return Until(() => SceneManager.GetActiveScene().name == Field, 10f, "voltar ao campo");
        yield return null;
        Assert.IsFalse(WorldMap.Current.IsBlocked(Hero.Position));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator DesempenhoDoCampoFicaAcimaDe30Quadros()
    {
        yield return new WaitForSecondsRealtime(1f);
        float start = Time.realtimeSinceStartup, worst = 0f;
        int frames = 0;
        while (Time.realtimeSinceStartup - start < 5f) { yield return null; frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
        float fps = frames / (Time.realtimeSinceStartup - start);
        string report = $"{fps:F1} fps, pior quadro {worst * 1000f:F1} ms, {Screen.width}x{Screen.height}, {MonsterController.All.Count} monstros, {Application.platform}";
        Debug.Log("DESEMPENHO CAMPO " + report);
        Assert.Greater(fps, 30f, report);
    }
}

internal static class CombatTestExtensions
{
    /// <summary>Derrota o monstro com golpes do jogador, pelo mesmo caminho do jogo.</summary>
    /// <summary>
    /// Um monstro da especie, sempre da mesma area. A ordem em MonsterController.All muda quando a cena e refeita,
    /// e metade de "rochas_sul" fica sob a barra de habilidades, onde o clique pega a interface.
    /// </summary>
    public static MonsterController Pick(string id) => MonsterController.All.Where(m => m.Data.id == id).OrderBy(m => m.GetComponentInParent<MonsterArea>().areaId is "pedreira_leste" or "clareira" ? 0 : 1).First();

    public static void DefeatedByHero(this MonsterController m) { while (!m.Body.Dead) m.Body.Receive(PlayerController.Body, new Fighter(Hammer).Strike(m.Body.Fighter, new Sure())); }

    private static readonly Stats Hammer = new Stats { maxHp = 1, attack = 30, accuracy = 100, interval = 1f, range = 99f };
    private class Sure : IDice { public float Roll() => 0.5f; }

    /// <summary>Golpe de teste aplicado pelo mesmo caminho do jogo.</summary>
    public static void Strike(this Combatant victim) => victim.Receive(null, new Fighter(Hammer).Strike(victim.Fighter, new Sure()));
}
