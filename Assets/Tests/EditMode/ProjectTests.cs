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

    private const string Scene = "Assets/Scenes/Solverde_City.unity";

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

    [Test]
    public void HeroiTemAsSeisAnimacoesEmOitoDirecoes()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/hero.controller");
        ChildAnimatorState[] states = controller.layers[0].stateMachine.states;
        CollectionAssert.AreEquivalent(new[] { "Idle", "Walk", "Attack", "Hit", "Death", "Skill" }, states.Select(s => s.state.name));
        foreach (ChildAnimatorState s in states)
        {
            var tree = (BlendTree)s.state.motion;
            Assert.AreEqual(8, tree.children.Length, s.state.name);
            Assert.IsTrue(tree.children.All(c => c.motion != null), s.state.name);
        }
    }

    [Test]
    public void CenaTemCidadeCompletaSemReferenciasPerdidas()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        foreach (Transform t in all) Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), t.name);
        foreach (SpriteRenderer r in all.Select(t => t.GetComponent<SpriteRenderer>()).Where(r => r != null)) Assert.IsNotNull(r.sprite, r.name);

        MapData map = MapData.Parse(Resources.Load<TextAsset>("Maps/solverde"));
        Assert.AreEqual(map.npcs.Length, Object.FindObjectsByType<NpcController>().Length);
        foreach (string layer in new[] { "Piso", "Caminhos", "Lajes", "Grama", "Vegetacao baixa", "Bloqueios" })
            Assert.Greater(all.First(t => t.name == layer).GetComponent<Tilemap>().GetUsedTilesCount(), 0, layer);
        int placed = new[] { "Construcoes", "Vegetacao", "Objetos", "Elementos superiores" }.Sum(g => all.First(t => t.name == g).childCount);
        Assert.AreEqual(map.objects.Length, placed);
        Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.path == Scene && s.enabled));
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
