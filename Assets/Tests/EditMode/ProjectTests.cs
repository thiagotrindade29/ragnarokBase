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

    [TestCase("hero")] [TestCase("guerreiro")] [TestCase("guerreiro_escudo")]
    public void HeroiTemAsSeisAnimacoesEmOitoDirecoes(string id)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/" + id + ".controller");
        ChildAnimatorState[] states = controller.layers[0].stateMachine.states;
        CollectionAssert.AreEquivalent(new[] { "Idle", "Walk", "Attack", "Hit", "Death", "Skill" }, states.Select(s => s.state.name));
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
    [TestCase("guerreiro")] [TestCase("guerreiro_escudo")]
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
        Assert.AreEqual(18, cast.Length);
        var texture = new Texture2D(2, 2);
        foreach (CharacterMeta c in cast)
        {
            bool monster = c.id.StartsWith("mob_"), npc = c.id.StartsWith("npc_");
            Vector2 cell = monster ? new Vector2(88, 80) : npc ? new Vector2(72, 80) : new Vector2(112, 96);
            Assert.AreEqual(cell.x * CharacterAnimator.Scale, c.fw, 1.01f, c.id);
            Assert.AreEqual(cell.y * CharacterAnimator.Scale, c.fh, 1.01f, c.id);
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

    [TestCase("mob_brotolho")] [TestCase("mob_musgorra")] [TestCase("mob_espinhaco")] [TestCase("mob_basatu")]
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

    [TestCase("solverde", "Assets/Scenes/Solverde_City.unity")] [TestCase("campos_do_sul", "Assets/Scenes/Campos_do_Sul.unity")]
    public void CenaTemMapaCompletoSemReferenciasPerdidas(string mapId, string path)
    {
        var scene = EditorSceneManager.OpenScene(path);
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        foreach (Transform t in all) Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), t.name);
        foreach (SpriteRenderer r in all.Select(t => t.GetComponent<SpriteRenderer>()).Where(r => r != null)) Assert.IsNotNull(r.sprite, r.name);

        MapData map = MapData.Parse(Resources.Load<TextAsset>("Maps/" + mapId));
        Assert.AreEqual(map.npcs.Length, Object.FindObjectsByType<NpcController>().Length);
        foreach (string layer in new[] { "Piso", "Caminhos", "Lajes", "Grama", "Vegetacao baixa", "Bloqueios" })
            Assert.Greater(all.First(t => t.name == layer).GetComponent<Tilemap>().GetUsedTilesCount(), 0, layer);
        int placed = new[] { "Construcoes", "Vegetacao", "Objetos", "Elementos superiores" }.Sum(g => all.First(t => t.name == g).childCount);
        Assert.AreEqual(map.objects.Length, placed);
        MonsterArea[] areas = Object.FindObjectsByType<MonsterArea>();
        Assert.AreEqual(map.zones.Length, areas.Length);
        foreach (MonsterArea a in areas) Assert.IsNotNull(a.prefab.GetComponent<MonsterController>(), a.areaId);
        MapExit[] exits = Object.FindObjectsByType<MapExit>();
        Assert.AreEqual(1, exits.Length);
        Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.path.EndsWith("/" + exits[0].scene + ".unity") && s.enabled), "saida para cena fora da build");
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
