using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Solverde;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

public class ProjectTests
{
    [TestCase(800, 450, true, true)]
    [TestCase(1068, -92, true, false)]
    [TestCase(1600, 450, true, false)]
    [TestCase(800, 450, false, false)]
    public void MouseForaDoJogoEIgnorado(int x, int y, bool foco, bool vale) => Assert.AreEqual(vale, Solverde.GameInput.PointerInside(new UnityEngine.Vector2(x, y), 1600, 900, foco));

    [Test]
    public void SpritesUsamImportacaoDePixelArt()
    {
        string[] paths = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        Assert.Greater(paths.Length, 150);
        foreach (string path in paths)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(TextureImporterType.Sprite, t.textureType, path);
            Assert.AreEqual(32f, t.spritePixelsPerUnit, path);
            Assert.AreEqual(FilterMode.Point, t.filterMode, path);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, t.textureCompression, path);
            Assert.IsFalse(t.mipmapEnabled, path);
            Assert.IsNotEmpty(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>(), path);
        }
    }

    [Test]
    public void SortingLayersExistemNaOrdem()
    {
        string[] names = SortingLayer.layers.Select(l => l.name).Where(n => Layers.All.Contains(n)).ToArray();
        CollectionAssert.AreEqual(Layers.All, names);
    }

    [Test]
    public void UrpUsaRenderer2D()
    {
        Assert.IsInstanceOf<UniversalRenderPipelineAsset>(GraphicsSettings.currentRenderPipeline);
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Renderer2DData>("Assets/Settings/Renderer2D.asset"));
    }

    [TestCase("hero")] [TestCase("guerreiro")] [TestCase("guerreiro_escudo")] [TestCase("aprendiz")] [TestCase("aprendiz_escudo")] [TestCase("arqueiro")]
    public void HeroiTemAsSeisAnimacoesEmOitoDirecoes(string id)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/" + id + ".controller");
        ChildAnimatorState[] states = controller.layers[0].stateMachine.states;
        CollectionAssert.AreEquivalent(new[] { "Idle", "Walk", "Attack", "Hit", "Death", "Skill" }.Concat(id == "arqueiro" || id.StartsWith("aprendiz") || id.StartsWith("guerreiro") ? new[] { "Sit" } : new string[0]), states.Select(s => s.state.name));
        foreach (ChildAnimatorState s in states)
        {
            var tree = (BlendTree)s.state.motion;
            Assert.AreEqual(8, tree.children.Length, s.state.name);
            Assert.IsTrue(tree.children.All(c => c.motion != null), s.state.name);
            for (int d = 0; d < 8; d++) Assert.AreEqual(CharacterAnimator.Directions[d], tree.children[d].position, s.state.name);
            // cada direcao usa os proprios quadros
            var first = tree.children.Select(c => AnimationUtility.GetObjectReferenceCurve((AnimationClip)c.motion, AnimationUtility.GetObjectReferenceCurveBindings((AnimationClip)c.motion)[0])[0].value).ToArray();
            Assert.AreEqual(8, first.Distinct().Count(), s.state.name);
        }
    }

    /// <summary>Mesma celula, mesmo pivo e mesma altura do protagonista anterior: a troca nao pode deslocar os pes.</summary>
    [TestCase("guerreiro")] [TestCase("guerreiro_escudo")] [TestCase("aprendiz")] [TestCase("aprendiz_escudo")] [TestCase("arqueiro")]
    public void GuerreiroTemEscalaEPivoDoProtagonista(string id)
    {
        foreach (string anim in new[] { "idle", "walk", "attack", "hit", "death", "skill" })
        {
            Sprite[] now = Sheet("hero", anim), next = Sheet(id, anim);
            Assert.AreEqual(now.Length, next.Length, anim);
            for (int i = 0; i < now.Length; i++) { Assert.AreEqual(now[i].rect, next[i].rect, anim); Assert.AreEqual(now[i].pivot, next[i].pivot, anim); }
        }
    }

    /// <summary>A escala do gerador de arte e a do codigo andam juntas, e nenhum quadro encosta na borda da celula (membro cortado).</summary>
    [Test]
    public void TodosOsPersonagensUsamAMesmaEscalaSemCortes()
    {
        CharacterMeta[] cast = JsonUtility.FromJson<CharacterMetaList>(System.IO.File.ReadAllText("Assets/Sprites/characters.json")).characters;
        Assert.AreEqual(28, cast.Length);
        var texture = new Texture2D(2, 2);
        foreach (CharacterMeta c in cast)
        {
            bool monster = c.id.StartsWith("mob_"), npc = c.id.StartsWith("npc_");
            // os moradores, o Ramalto e os monstros das Minas tem celula propria, com folga para chapeu, elmo, cajado e galhada; o Kargath, uma ainda maior
            Vector2 cell = c.id == "mob_kargath" ? new Vector2(176, 168) : npc || "mob_ramalto mob_morcego mob_rastejador mob_golem mob_sentinela".Contains(c.id) ? new Vector2(112, 112) : (monster ? new Vector2(88, 80) : new Vector2(112, 96)) * CharacterAnimator.Scale;
            Assert.AreEqual(cell.x, c.fw, 1.01f, c.id);
            Assert.AreEqual(cell.y, c.fh, 1.01f, c.id);
            foreach (AnimMeta a in c.anims)
            {
                texture.LoadImage(System.IO.File.ReadAllBytes("Assets/Sprites/" + a.file));
                Assert.AreEqual(new Vector2Int(c.fw * a.frames, c.fh * 8), new Vector2Int(texture.width, texture.height), a.file);
                Color32[] px = texture.GetPixels32();
                for (int i = 0; i < px.Length; i++)
                {
                    if (px[i].a == 0) continue;
                    int x = i % texture.width % c.fw, y = i / texture.width % c.fh;
                    if (x == 0 || y == 0 || x == c.fw - 1 || y == c.fh - 1) Assert.Fail(a.file + ": desenho cortado na borda da celula");
                }
            }
        }
        Object.DestroyImmediate(texture);
    }

    private static Sprite[] Sheet(string id, string anim) => AssetDatabase.LoadAllAssetsAtPath($"Assets/Sprites/Characters/{id}/{id}_{anim}.png").OfType<Sprite>().OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();

    [TestCase("mob_brotolho")] [TestCase("mob_musgorra")] [TestCase("mob_espinhaco")] [TestCase("mob_basatu")] [TestCase("mob_ramalto")]
    public void MonstroTemAnimacoesDadosEPrefab(string id)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/" + id + ".controller");
        ChildAnimatorState[] states = controller.layers[0].stateMachine.states;
        CollectionAssert.AreEquivalent(new[] { "Idle", "Walk", "Attack", "Hit", "Death" }, states.Select(s => s.state.name));
        foreach (ChildAnimatorState s in states) Assert.AreEqual(8, ((BlendTree)s.state.motion).children.Count(c => c.motion != null), s.state.name);
        MonsterData data = CombatData.Load().Monster(id);
        Assert.Greater(data.stats.maxHp, 0);
        Assert.Greater(data.leash, data.sight);
    }

    [Test]
    public void PlacaSobeSoOBastanteParaNaoCobrirOutra()
    {
        var placed = new List<Rect> { new Rect(0f, 100f, 80f, 16f), new Rect(60f, 80f, 80f, 16f) };
        Assert.AreEqual(0f, Paint.LiftOver(new Rect(200f, 100f, 50f, 16f), placed, 3f), "longe das outras");
        float lift = Paint.LiftOver(new Rect(50f, 104f, 80f, 16f), placed, 3f);
        Assert.AreEqual(43f, lift, 0.001f, "passa por cima das duas");
        var moved = new Rect(50f, 104f - lift, 80f, 16f);
        foreach (Rect r in placed) Assert.IsFalse(moved.Overlaps(r));
    }

    /// <summary>O arredondamento deixava duas placas encostadas para sempre e congelava o jogo ao chegar na cidade.</summary>
    [Test, Timeout(20000)]
    public void PlacasEncostadasSempreEncontramLugar()
    {
        var dice = new System.Random(7);
        foreach (float k in new[] { 1f, 1.0666667f, 1.25f, 1.5f })
            for (int n = 0; n < 20000; n++)
            {
                float y = (float)(dice.NextDouble() * 1000), h = 16f * k;
                var placed = new List<Rect> { new Rect(100f, y, 120f, h), new Rect(180f, y - h * 1.3f, 120f, h) };
                var sign = new Rect(130f, y + (float)(dice.NextDouble() * 2 - 1) * h, 120f, h);
                sign.y -= Paint.LiftOver(sign, placed, 3f * k);
                foreach (Rect p in placed) Assert.IsTrue(sign.yMax <= p.y + 0.01f || sign.y >= p.yMax - 0.01f, $"placas cobertas: {sign} e {p}");
            }
        Paint.LiftOver(new Rect(0f, float.NaN, 10f, 16f), new List<Rect> { new Rect(0f, 0f, 10f, 16f) }, 3f);
    }

    [TestCase("solverde")] [TestCase("campos_do_sul")] [TestCase("minas_de_solverde")]
    public void ConstrucoesEArvoresNaoFechamNenhumCaminho(string mapId)
    {
        MapData map = MapData.Parse(Resources.Load<TextAsset>("Maps/" + mapId));
        int cell = map.collisionCell, h = map.collision.Length, w = map.collision[0].Length;
        // espaco de duas celulas: cabe o corpo do personagem com folga
        bool Free(int x, int y) => x >= 0 && y >= 0 && x + 1 < w && y + 1 < h && map.collision[y][x] == '0' && map.collision[y][x + 1] == '0' && map.collision[y + 1][x] == '0' && map.collision[y + 1][x + 1] == '0';
        var seen = new HashSet<(int x, int y)>();
        var queue = new Queue<(int x, int y)>();
        void Visit(int x, int y) { if (Free(x, y) && seen.Add((x, y))) queue.Enqueue((x, y)); }
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) Visit(map.spawnX / cell + i, map.spawnY / cell + j);
        while (queue.Count > 0) { var (x, y) = queue.Dequeue(); Visit(x + 1, y); Visit(x - 1, y); Visit(x, y + 1); Visit(x, y - 1); }
        bool Near(float px, float py) => seen.Any(q => Mathf.Abs((q.x + 1) * cell - px) <= 48f && Mathf.Abs((q.y + 1) * cell - py) <= 48f);
        foreach (MapNpc n in map.npcs) Assert.IsTrue(Near(n.x, n.y), n.name);
        foreach (MapExitData e in map.exits) Assert.IsTrue(Near(e.x + e.w / 2f, e.y + e.h / 2f), e.label);
        foreach (MapZone z in map.zones) Assert.IsTrue(seen.Any(q => q.x * cell >= z.x && q.x * cell < z.x + z.w && q.y * cell >= z.y && q.y * cell < z.y + z.h), z.id);
    }

    [TestCase("solverde", "Assets/Scenes/Solverde_City.unity")] [TestCase("campos_do_sul", "Assets/Scenes/Campos_do_Sul.unity")] [TestCase("minas_de_solverde", "Assets/Scenes/Minas_de_Solverde.unity")]
    public void CenaTemMapaCompletoSemReferenciasPerdidas(string mapId, string path)
    {
        var scene = EditorSceneManager.OpenScene(path);
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        foreach (Transform t in all) Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), t.name);
        foreach (SpriteRenderer r in all.Select(t => t.GetComponent<SpriteRenderer>()).Where(r => r != null)) Assert.IsNotNull(r.sprite, r.name);

        MapData map = MapData.Parse(Resources.Load<TextAsset>("Maps/" + mapId));
        Assert.AreEqual(map.npcs.Length, Object.FindObjectsByType<NpcController>().Length);
        if (!string.IsNullOrEmpty(map.backdrop)) Assert.AreEqual(20, all.Count(t => t.name.StartsWith("Chao ")), "o chao pintado tem 5 x 4 pedacos");
        else foreach (string layer in new[] { "Piso", "Caminhos", "Lajes", "Guias", "Grama", "Luz na grama", "Vegetacao baixa", "Bloqueios" })
            Assert.Greater(all.First(t => t.name == layer).GetComponent<Tilemap>().GetUsedTilesCount(), 0, layer);
        Assert.AreEqual(map.HasWater, all.Any(t => t.name == "Rio"), "rio");
        int placed = new[] { "Construcoes", "Vegetacao", "Objetos", "Elementos superiores" }.Sum(g => all.First(t => t.name == g).childCount);
        Assert.AreEqual(map.objects.Length, placed);
        MonsterArea[] areas = Object.FindObjectsByType<MonsterArea>();
        Assert.AreEqual(map.zones.Length, areas.Length);
        foreach (MonsterArea a in areas) Assert.IsNotNull(a.prefab.GetComponent<MonsterController>(), a.areaId);
        MapExit[] exits = Object.FindObjectsByType<MapExit>();
        Assert.AreEqual(map.exits.Length, exits.Length);
        foreach (MapExit e in exits) Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.path.EndsWith("/" + e.scene + ".unity") && s.enabled), "saida para cena fora da build");
        Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.path == path && s.enabled));
    }

    [TestCase(1600, 900)] [TestCase(1920, 1080)] [TestCase(1280, 720)] [TestCase(2560, 1440)] [TestCase(3840, 2160)] [TestCase(2560, 1080)] [TestCase(1024, 768)]
    public void EnquadramentoAfastadoRespeitaOsLimites(int w, int h)
    {
        float far = WorldView.HeightFor(0, w, h, 48 * 32, 42 * 32), mid = WorldView.HeightFor(1, w, h, 48 * 32, 42 * 32), near = WorldView.HeightFor(2, w, h, 48 * 32, 42 * 32);
        Assert.LessOrEqual(far * w / h, 48 * 32 + 0.5f);
        Assert.GreaterOrEqual(far, mid);
        Assert.GreaterOrEqual(mid, near);
        Assert.GreaterOrEqual(near, 500f);
        if (w * 9 == h * 16) Assert.That(50f / far, Is.InRange(0.05f, 0.07f), "personagem entre 5% e 7% da altura");
    }
}
