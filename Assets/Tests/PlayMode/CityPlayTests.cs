using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Solverde;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Joga a cena Solverde_City com cliques simulados em coordenadas de tela, pelo mesmo caminho da entrada real.</summary>
public class CityPlayTests
{
    private FakeInput input;
    private PlayerController player;
    private PathMover mover;
    private Hud hud;

    private Vector2 Feet => player.transform.position;
    private static Vector2 Spawn => WorldMap.Current.Data.ToWorld(WorldMap.Current.Data.spawnX, WorldMap.Current.Data.spawnY);

    [UnitySetUp]
    public IEnumerator Load()
    {
        TestSession.Begin();
        input = new FakeInput();
        GameInput.Use(input);
        Random.InitState(7);
        yield return SceneManager.LoadSceneAsync("Solverde_City");
        yield return null;
        player = Object.FindAnyObjectByType<PlayerController>();
        mover = player.GetComponent<PathMover>();
        hud = Object.FindAnyObjectByType<Hud>();
    }

    [TearDown]
    public void Restore() { GameInput.Use(null); Time.timeScale = 1f; Time.captureDeltaTime = 0f; TestSession.End(); }

    private IEnumerator Click(Vector2 world)
    {
        input.Target = world;
        input.ClickDown = true;
        yield return null;
        input.ClickDown = false;
    }

    private IEnumerator Until(System.Func<bool> done, float seconds)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado");
    }

    private IEnumerator Teleport(Vector2 p) { mover.Stop(); player.transform.position = p; yield return new WaitForSeconds(1.2f); }

    /// <summary>Quadros reais na velocidade normal do jogo. O limite e folgado para nao depender da maquina.</summary>
    [UnityTest]
    public IEnumerator DesempenhoFicaAcimaDe30Quadros()
    {
        yield return new WaitForSecondsRealtime(1f);
        float start = Time.realtimeSinceStartup, worst = 0f;
        int frames = 0;
        while (Time.realtimeSinceStartup - start < 5f) { yield return null; frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
        float fps = frames / (Time.realtimeSinceStartup - start);
        string report = $"{fps:F1} fps, pior quadro {worst * 1000f:F1} ms, {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}, {Application.platform}";
        Debug.Log("DESEMPENHO " + report);
        Assert.Greater(fps, 30f, report);
    }

    [UnityTest]
    public IEnumerator CenaInicializaComJogadorNpcsECamera()
    {
        Assert.AreEqual(43, NpcController.All.Count);
        Assert.That(Vector2.Distance(Feet, Spawn), Is.LessThan(0.01f));
        Assert.IsTrue(WorldView.Current.View.Contains(Feet));
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator CliqueNoChaoAndaEPara()
    {
        Vector2 goal = Spawn + new Vector2(2f, -0.5f);
        Assert.IsFalse(WorldMap.Current.IsBlocked(goal));
        yield return Click(goal);
        Assert.IsTrue(mover.IsMoving);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Walk"));
        yield return Until(() => !mover.IsMoving, 5f);
        yield return null;
        yield return null;
        Assert.That(Vector2.Distance(Feet, goal), Is.LessThan(0.05f));
        Assert.IsTrue(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Idle"));
    }

    [UnityTest]
    public IEnumerator NovoCliqueSubstituiODestino()
    {
        Vector2 first = Spawn + new Vector2(2.5f, -0.5f), second = Spawn + new Vector2(-0.5f, -1.5f);
        Assert.IsFalse(WorldMap.Current.IsBlocked(second));
        yield return Click(first);
        yield return new WaitForSeconds(0.3f);
        yield return Click(second);
        Assert.That(Vector2.Distance(mover.Destination, second), Is.LessThan(0.05f));
        yield return Until(() => !mover.IsMoving, 5f);
        Assert.That(Vector2.Distance(Feet, second), Is.LessThan(0.05f));
    }

    [UnityTest]
    public IEnumerator PersonagemViraNasOitoDirecoes()
    {
        var animator = player.GetComponent<CharacterAnimator>();
        var sprite = player.GetComponent<SpriteRenderer>();
        var seen = new HashSet<string>();
        for (int d = 0; d < 8; d++)
        {
            animator.Face(CharacterAnimator.Directions[d]);
            yield return null;
            yield return null;
            int index = int.Parse(sprite.sprite.name.Substring(sprite.sprite.name.LastIndexOf('_') + 1));
            int columns = Mathf.RoundToInt(sprite.sprite.texture.width / sprite.sprite.rect.width);
            Assert.AreEqual(d, index / columns, "linha do spritesheet para a direcao " + d);
            seen.Add(sprite.sprite.name);
        }
        Assert.AreEqual(8, seen.Count);
    }

    [UnityTest]
    public IEnumerator AcoesTocamEVoltamParaIdle()
    {
        Animator a = player.GetComponent<Animator>();
        foreach (CharacterAction action in System.Enum.GetValues(typeof(CharacterAction)))
        {
            input.Action = action;
            yield return null;
            input.Action = null;
            yield return Until(() => a.GetCurrentAnimatorStateInfo(0).IsName(action.ToString()), 1f);
            yield return Until(() => a.GetCurrentAnimatorStateInfo(0).IsName("Idle"), 6f);
        }
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaminhadasLongasNuncaEntramEmColisao()
    {
        Collider2D walls = GameObject.Find("Bloqueios").GetComponent<CompositeCollider2D>();
        Time.captureDeltaTime = 0.05f; // passo fixo: mesma quantidade de amostras em qualquer maquina
        int samples = 0;
        foreach (NpcController n in NpcController.All.Where(q => q.wanderRadius <= 0f).ToArray())
        {
            Vector2 goal = (Vector2)n.transform.position + Vector2.down * 0.8f;
            Assert.IsTrue(mover.MoveTo(goal), "sem caminho ate " + n.displayName);
            float limit = Time.time + 60f;
            while (mover.IsMoving && Time.time < limit)
            {
                Assert.IsFalse(WorldMap.Current.IsBlocked(Feet), "celula bloqueada em " + Feet);
                Assert.IsFalse(walls.OverlapPoint(Feet), "colisor em " + Feet);
                samples++;
                yield return null;
            }
            Assert.IsFalse(mover.IsMoving, "nao chegou a " + n.displayName);
            Assert.That(Vector2.Distance(Feet, mover.Destination), Is.LessThan(0.05f));
        }
        Assert.Greater(samples, 500);
    }

    [UnityTest]
    public IEnumerator CliqueEmObstaculoVaiAoPontoLivreMaisProximo()
    {
        Transform fountain = GameObject.Find("Objetos").GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("fountain"));
        Vector2 inside = (Vector2)fountain.position + Vector2.up;
        Assert.IsTrue(WorldMap.Current.IsBlocked(inside));
        yield return Click(inside);
        yield return Until(() => !mover.IsMoving, 8f);
        Assert.IsFalse(WorldMap.Current.IsBlocked(Feet));
        Assert.That(Vector2.Distance(Feet, inside), Is.LessThan(3f));
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator TodosOsNpcsConversamPorClique()
    {
        foreach (NpcController n in NpcController.All.ToArray())
        {
            n.wanderRadius = 0f;
            n.GetComponent<PathMover>().Stop();
            Assert.IsTrue(mover.MoveTo((Vector2)n.transform.position + Vector2.down * 0.8f), n.displayName);
            Vector2 near = mover.Destination;
            yield return Teleport(near);
            yield return Click((Vector2)n.transform.position + Vector2.up * 0.6f);
            yield return Until(() => hud.IsTalking, 4f);
            Assert.IsTrue(hud.IsTalking, n.displayName);
            for (int i = 0; i < 9 && hud.IsTalking; i++) { input.ClickDown = true; yield return null; input.ClickDown = false; yield return null; }
            Assert.IsFalse(hud.IsTalking, "dialogo nao fechou: " + n.displayName);
            Assert.AreEqual(Progress.Data.Tables.Shops.ContainsKey(n.displayName), hud.Windows.Shopping, "loja de " + n.displayName);
            hud.Windows.Close();
        }
    }

    /// <summary>A area de clique cobre o corpo desenhado, da cabeca aos pes, e nao vai muito alem dele.</summary>
    [UnityTest]
    public IEnumerator CliqueAcompanhaOTamanhoDosPersonagens()
    {
        foreach (NpcController n in NpcController.All.ToArray()) n.wanderRadius = 0f;
        NpcController guard = NpcController.All.First(n => n.GetComponent<SpriteRenderer>().sprite.name.StartsWith("npc_guard"));
        foreach (NpcController n in NpcController.All.Where(n => n != guard).ToArray()) n.gameObject.SetActive(false);
        Vector2 feet = guard.transform.position;
        Assert.AreEqual(guard, NpcController.At(feet + Vector2.up * 1.9f), "cabeca");
        Assert.AreEqual(guard, NpcController.At(feet + new Vector2(0.5f, 0.6f)), "ombro");
        Assert.IsNull(NpcController.At(feet + Vector2.up * 2.4f), "acima da cabeca");
        Assert.IsNull(NpcController.At(feet + new Vector2(0.8f, 0.6f)), "ao lado");
        Assert.AreEqual(1.6f * CharacterAnimator.Scale, PlayerController.Body.Height, 0.001f);
        yield return null;
    }

    [UnityTest]
    public IEnumerator PlacasDosMoradoresNaoSeCobrem()
    {
        // junta quem passeia com uma lojista: o caso que se via na praca
        NpcController shop = NpcController.All.First(n => n.displayName == "Mirela"), walker = NpcController.All.First(n => n.displayName == "Sylwen");
        player.transform.position = shop.transform.position + Vector3.down * 2f;
        walker.wanderRadius = 0.01f;
        walker.transform.position = shop.transform.position + new Vector3(1.2f, 0.1f);
        yield return new WaitForSeconds(1.5f);
        List<Rect> signs = Hud.Current.SignRects;
        Assert.Greater(signs.Count, 5);
        for (int i = 0; i < signs.Count; i++) for (int j = 0; j < i; j++) Assert.IsFalse(signs[i].Overlaps(signs[j]), i + " cobre " + j);
    }

    [UnityTest]
    public IEnumerator OrdemVisualSegueOsPes()
    {
        Transform tree = GameObject.Find("Vegetacao").GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("tree_ancient"));
        var hero = player.GetComponent<SpriteRenderer>();
        var other = tree.GetComponent<SpriteRenderer>();
        Assert.AreEqual(other.sortingLayerID, hero.sortingLayerID);
        player.transform.position = tree.position + Vector3.up * 1.5f;
        yield return null;
        yield return null;
        Assert.Less(hero.sortingOrder, other.sortingOrder, "atras da arvore");
        player.transform.position = tree.position + Vector3.down;
        yield return null;
        yield return null;
        Assert.Greater(hero.sortingOrder, other.sortingOrder, "na frente da arvore");
    }

    [UnityTest]
    public IEnumerator CopasETelhadosFicamTranslucidos()
    {
        foreach (string id in new[] { "tree_ancient", "inn_tavern", "bush_big", "tree_sapling" })
        {
            var r = Object.FindObjectsByType<FadeWhenHiding>().First(f => f.name.StartsWith(id)).GetComponent<SpriteRenderer>();
            player.transform.position = r.transform.position + Vector3.up * Mathf.Min(1.6f, r.bounds.size.y * 0.4f);
            yield return new WaitForSeconds(0.5f);
            Assert.That(r.color.a, Is.LessThan(0.5f), id);
            player.transform.position = r.transform.position + Vector3.down * 2f;
            yield return new WaitForSeconds(0.5f);
            Assert.That(r.color.a, Is.EqualTo(1f).Within(0.01f), id);
        }
    }

    [UnityTest]
    public IEnumerator ZoomTemTresNiveisComLimitesESuavidade()
    {
        WorldView v = WorldView.Current;
        float far = v.View.height;
        Assert.AreEqual(0, v.Level);
        var heights = new List<float> { far };
        for (int i = 0; i < 4; i++) // o quarto passo nao pode aproximar alem do limite
        {
            input.Zoom = 1;
            yield return null;
            input.Zoom = 0;
            float before = heights[heights.Count - 1], now = v.View.height;
            if (i < 2 && Screen.height >= 600) Assert.That(now, Is.LessThan(before + 0.001f).And.GreaterThan(before * 0.8f), "a troca precisa ser gradual");
            yield return new WaitForSeconds(1f);
            heights.Add(v.View.height);
        }
        Assert.AreEqual(2, v.Level);
        Assert.That(heights[4], Is.EqualTo(heights[2]).Within(0.001f));
        for (int i = 0; i < 4; i++) { input.Zoom = -1; yield return null; input.Zoom = 0; }
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(0, v.Level);
        Assert.That(v.View.height, Is.EqualTo(far).Within(0.01f));
    }

    [UnityTest]
    public IEnumerator CameraAlcancaOJogadorEFicaDentroDoMapa()
    {
        MapData map = WorldMap.Current.Data;
        foreach (Vector2 p in new[] { new Vector2(1f, -7f), new Vector2(map.width - 1f, 1f - map.height), new Vector2(map.width / 2f, -map.height / 2f) })
        {
            yield return Teleport(p);
            Rect r = WorldView.Current.View;
            Assert.IsTrue(r.xMin >= -0.01f && r.xMax <= map.width + 0.01f && r.yMax <= 0.01f && r.yMin >= -map.height - 0.01f, r.ToString());
            Assert.IsTrue(r.Contains(p), "jogador fora da tela em " + p);
        }
        Vector2 q = new Vector2(20f, -20f);
        Assert.That(Vector2.Distance(q, WorldView.Current.ScreenToWorld(WorldView.Current.WorldToScreen(q))), Is.LessThan(0.001f));
    }
}
