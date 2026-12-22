using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Solverde.EditorTools
{
    /// <summary>
    /// Monta a cena da cidade a partir de Resources/Maps/solverde.json: tiles, paletas, prefabs, personagens, luz e camera.
    /// Menu: Solverde > Montar cidade inicial. Roda sozinho na primeira abertura do projeto.
    /// Atencao: remonta a cena do zero; ajustes manuais devem ir para outra cena ou para Tools/PixelForge/map.mjs.
    /// </summary>
    public static class CityBuilder
    {
        public const string ScenePath = "Assets/Scenes/Solverde_City.unity";
        private const string MapPath = "Assets/Resources/Maps/solverde.json";
        private static readonly string[] Terrain = { "cobble", "dirt", "flag", "grass", "decals" };

        [InitializeOnLoadMethod]
        private static void FirstOpen()
        {
            if (Application.isBatchMode || File.Exists(ScenePath)) return;
            EditorApplication.delayCall += () => { if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode) Build(); };
        }

        [MenuItem("Solverde/Montar cidade inicial")]
        private static void BuildFromMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Solverde", "A cena Solverde_City sera remontada do zero e ajustes manuais nela serao perdidos.", "Remontar", "Cancelar")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            try
            {
                Progress("Configurando URP 2D", 0.02f);
                ProjectSetup.Run();
                Material lit = ProjectSetup.Material("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
                Material shadow = ProjectSetup.Material("Sombra", "Solverde/SombraUnica");

                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
                MapData map = MapData.Parse(json);
                shadow.SetColor("_ShadowColor", new Color(0.149f, 0.11f, 0.29f, map.shadowAlpha));
                EditorUtility.SetDirty(shadow);
                ObjectMeta[] objects = JsonUtility.FromJson<ObjectMetaList>(File.ReadAllText(ArtImporter.Root + "objects.json")).objects;
                CharacterMeta[] characters = JsonUtility.FromJson<CharacterMetaList>(File.ReadAllText(ArtImporter.Root + "characters.json")).characters;

                Progress("Importando pixel art", 0.1f);
                SliceAll(objects, characters);

                Progress("Criando tiles e paletas", 0.45f);
                foreach (string t in Terrain) BuildTiles(t);

                Progress("Criando prefabs", 0.6f);
                Dictionary<string, GameObject> props = objects.ToDictionary(o => o.id, o => BuildProp(o, lit, shadow));
                Dictionary<string, GameObject> cast = characters.ToDictionary(c => c.id, c => CharacterBuilder.Build(c, lit, shadow));

                Progress("Montando a cena", 0.9f);
                BuildScene(map, props, cast, lit);
                Debug.Log("Solverde: cidade montada em " + ScenePath + ". Pressione Play.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private static void Progress(string text, float value) => EditorUtility.DisplayProgressBar("Solverde", text, value);

        private static void SliceAll(ObjectMeta[] objects, CharacterMeta[] characters)
        {
            var center = new Vector2(0.5f, 0.5f);
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string t in Terrain) ArtImporter.Slice("Tiles/tiles_" + t + ".png", 32, 32, center);
                ArtImporter.Slice("Effects/char_shadow.png", 0, 0, center);
                ArtImporter.Slice("Effects/click_marker.png", 40, 24, center);
                foreach (ObjectMeta o in objects)
                {
                    ArtImporter.Slice(o.file, o.w, o.h, new Vector2((float)o.ax / o.w, 1f - (float)o.ay / o.h));
                    if (!string.IsNullOrEmpty(o.shadow)) ArtImporter.Slice(o.shadow, o.sw, o.sh, new Vector2((float)o.sax / o.sw, 1f - (float)o.say / o.sh));
                }
                foreach (CharacterMeta c in characters) CharacterBuilder.Slice(c);
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        // ---------- tiles ----------
        private static void BuildTiles(string name)
        {
            Directory.CreateDirectory("Assets/Tilemaps");
            string path = "Assets/Tilemaps/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            Sprite[] sprites = ArtImporter.Load("Tiles/tiles_" + name + ".png");
            var tiles = new TileBase[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = sprites[i].name;
                tile.sprite = sprites[i];
                tile.colliderType = Tile.ColliderType.None;
                if (i == 0) AssetDatabase.CreateAsset(tile, path); else AssetDatabase.AddObjectToAsset(tile, path);
                tiles[i] = tile;
            }
            AssetDatabase.SaveAssets();
            BuildPalette(name, tiles);
        }

        private static TileBase[] LoadTiles(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/Tilemaps/" + name + ".asset").OfType<Tile>().OrderBy(t => int.Parse(t.sprite.name.Substring(t.sprite.name.LastIndexOf('_') + 1))).ToArray();

        private static void BuildPalette(string name, TileBase[] tiles)
        {
            const string folder = "Assets/Tilemaps/Palettes";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            string path = folder + "/Paleta_" + name + ".prefab";
            AssetDatabase.DeleteAsset(path);
            GridPaletteUtility.CreateNewPalette(folder, "Paleta_" + name, GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Tilemap map = root.GetComponentInChildren<Tilemap>();
                int columns = name == "cobble" ? 8 : 16;
                for (int i = 0; i < tiles.Length; i++) map.SetTile(new Vector3Int(i % columns, -(i / columns), 0), tiles[i]);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ---------- prefabs de cenario ----------
        private static GameObject BuildProp(ObjectMeta o, Material lit, Material shadow)
        {
            string folder = "Assets/Prefabs/" + Path.GetDirectoryName(o.file);
            Directory.CreateDirectory(folder);
            var go = new GameObject(o.id);
            try
            {
                Sprite[] sprites = ArtImporter.Load(o.file);
                SpriteRenderer sprite = AddSprite(go, sprites[0], lit, o.upper ? Layers.Upper : o.flat ? Layers.LowPlants : Layers.World);
                sprite.spriteSortPoint = SpriteSortPoint.Pivot;
                if (o.flat) sprite.sortingOrder = 2; else go.AddComponent<YSort>();
                if (!o.flat && !o.upper && o.h >= 90) go.AddComponent<FadeWhenHiding>();
                if (o.frames > 1) go.AddComponent<SpriteLoop>().Setup(sprites, 7f, true);
                if (!string.IsNullOrEmpty(o.shadow)) AddSprite(Child(go, "Sombra"), ArtImporter.Load(o.shadow)[0], shadow, Layers.Shadows);
                if (o.colW > 0)
                {
                    var box = go.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(o.colW, o.colH) / 32f;
                    box.offset = new Vector2(0f, o.colH / 64f);
                }
                if (o.lightY > 0)
                {
                    GameObject lamp = Child(go, "Luz");
                    lamp.transform.localPosition = new Vector3(o.lightX, o.lightY) / 32f;
                    Light2D light = ProjectSetup.Light(lamp, Light2D.LightType.Point, new Color(1f, 0.84f, 0.51f), 0.5f);
                    light.pointLightInnerRadius = 0.2f;
                    light.pointLightOuterRadius = 2f;
                }
                return PrefabUtility.SaveAsPrefabAsset(go, folder + "/" + o.id + ".prefab");
            }
            finally { Object.DestroyImmediate(go); }
        }

        private static GameObject Child(GameObject parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent.transform, false); return go; }

        private static SpriteRenderer AddSprite(GameObject go, Sprite sprite, Material material, string layer)
        {
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = material;
            r.sortingLayerName = layer;
            return r;
        }

        // ---------- cena ----------
        private static void BuildScene(MapData map, Dictionary<string, GameObject> props, Dictionary<string, GameObject> cast, Material lit)
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // criar a cena descarrega assets sem uso: tudo que ela referencia e lido do disco daqui em diante
            TileBase[][] tiles = Terrain.Select(LoadTiles).ToArray();
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            lit = ProjectSetup.Material("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            var world = new GameObject("Mundo");
            world.AddComponent<WorldMap>().SetMap(json);

            GameObject terrain = Child(world, "Terrenos");
            terrain.AddComponent<Grid>();
            Layer(terrain, "Piso", Layers.Ground, 0, map, map.ground, tiles[0], lit);
            Layer(terrain, "Caminhos", Layers.Paths, 0, map, map.dirt, tiles[1], lit);
            Layer(terrain, "Lajes", Layers.Paths, 1, map, map.flag, tiles[2], lit);
            Layer(terrain, "Grama", Layers.LowPlants, 0, map, map.grass, tiles[3], lit);
            Layer(terrain, "Vegetacao baixa", Layers.LowPlants, 1, map, map.decals, tiles[4], lit);
            Collision(world, map);

            var groups = new Dictionary<string, Transform>();
            foreach (string g in new[] { "Construcoes", "Vegetacao", "Objetos", "Elementos superiores" }) groups[g] = Child(world, g).transform;
            foreach (MapObject o in map.objects)
            {
                GameObject prefab = props[o.id];
                string path = AssetDatabase.GetAssetPath(prefab);
                string group = prefab.GetComponent<SpriteRenderer>().sortingLayerName == Layers.Upper ? "Elementos superiores" : path.Contains("/Buildings/") ? "Construcoes" : path.Contains("/Vegetation/") ? "Vegetacao" : "Objetos";
                Place(prefab, groups[group], map.ToWorld(o.x, o.y));
            }

            Transform people = Child(world, "Personagens").transform;
            foreach (MapNpc n in map.npcs)
            {
                GameObject go = Place(cast[n.sprite], people, map.ToWorld(n.x, n.y));
                go.name = n.name;
                go.GetComponent<CharacterAnimator>().StartDirection = n.dir;
                go.GetComponent<PathMover>().Speed = 1.5f;
                var npc = go.AddComponent<NpcController>();
                npc.displayName = n.name;
                npc.sign = n.sign;
                npc.lines = n.lines;
                npc.wanderRadius = n.wander / map.tile;
            }

            GameObject marker = Child(world, "Marcador de clique");
            Sprite[] frames = ArtImporter.Load("Effects/click_marker.png");
            AddSprite(marker, frames[0], lit, Layers.LowPlants).sortingOrder = 3;
            var loop = marker.AddComponent<SpriteLoop>();
            loop.Setup(frames, 8f, false);
            marker.SetActive(false);

            GameObject player = Place(cast["hero"], people, map.ToWorld(map.spawnX, map.spawnY));
            player.name = "Jogador";
            var hud = new GameObject("Interface").AddComponent<Hud>();
            hud.SetPlayer(player.transform);
            player.AddComponent<PlayerController>().Setup(loop, hud);

            Transform areas = Child(world, "Areas de monstros").transform;
            foreach (MapZone z in map.zones)
            {
                GameObject go = Child(areas.gameObject, z.id);
                go.transform.position = map.ToWorld(z.x + z.w / 2f, z.y + z.h / 2f);
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(z.w, z.h) / map.tile;
                var area = go.AddComponent<MonsterArea>();
                area.areaId = z.id; area.monsterId = z.monster; area.maxAlive = z.max;
            }

            ProjectSetup.Light(new GameObject("Luz global"), Light2D.LightType.Global, new Color(map.ambient[0] / 255f, map.ambient[1] / 255f, map.ambient[2] / 255f), 1f);
            Camera(player.transform);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        private static GameObject Place(GameObject prefab, Transform parent, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = position;
            var sort = go.GetComponent<YSort>();
            if (sort != null) sort.Apply();
            return go;
        }

        private static void Layer(GameObject grid, string name, string sorting, int order, MapData map, int[] indices, TileBase[] tiles, Material lit)
        {
            GameObject go = Child(grid, name);
            var tilemap = go.AddComponent<Tilemap>();
            var renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingLayerName = sorting;
            renderer.sortingOrder = order;
            renderer.sharedMaterial = lit;
            for (int i = 0; i < indices.Length; i++)
            {
                if (indices[i] < 0) continue;
                if (tiles[indices[i]] == null) throw new System.InvalidOperationException("Tile ausente em " + name + ": " + indices[i]);
                tilemap.SetTile(new Vector3Int(i % map.width, -1 - i / map.width, 0), tiles[indices[i]]);
            }
        }

        private static void Collision(GameObject world, MapData map)
        {
            const string path = "Assets/Tilemaps/colisao.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.colliderType = Tile.ColliderType.Grid;
                AssetDatabase.CreateAsset(tile, path);
            }
            GameObject go = Child(world, "Colisoes");
            float size = (float)map.collisionCell / map.tile;
            go.AddComponent<Grid>().cellSize = new Vector3(size, size, 0f);
            GameObject layer = Child(go, "Bloqueios");
            var tilemap = layer.AddComponent<Tilemap>();
            layer.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            layer.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
            layer.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
            for (int y = 0; y < map.collision.Length; y++)
                for (int x = 0; x < map.collision[y].Length; x++)
                    if (map.collision[y][x] == '1') tilemap.SetTile(new Vector3Int(x, -1 - y, 0), tile);
        }

        private static void Camera(Transform player)
        {
            var go = new GameObject("Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(player.position.x, player.position.y, -10f);
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = WorldView.Heights[0] / 2f / ArtImporter.PixelsPerUnit;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(22, 18, 31, 255);
            camera.allowHDR = false;
            camera.allowMSAA = false;
            go.AddComponent<AudioListener>();
            var pixel = go.AddComponent<PixelPerfectCamera>();
            pixel.assetsPPU = ArtImporter.PixelsPerUnit;
            pixel.refResolutionX = 1344;
            pixel.refResolutionY = WorldView.Heights[0];
            pixel.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;

            // tela: mostra a imagem do mundo com ampliacao nitida
            var screen = new GameObject("Tela");
            var canvas = screen.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100;
            var image = Child(screen, "Mundo").AddComponent<RawImage>();
            image.raycastTarget = false;
            image.material = ProjectSetup.Material("PixelNitido", "Solverde/PixelNitido");
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            var backdrop = Child(screen, "Camera da tela").AddComponent<Camera>(); // limpa a tela; o mundo vai para a textura
            backdrop.orthographic = true;
            backdrop.cullingMask = 0;
            backdrop.clearFlags = CameraClearFlags.SolidColor;
            backdrop.backgroundColor = camera.backgroundColor;
            backdrop.depth = 1f;

            go.AddComponent<WorldView>().Setup(player, image);
        }
    }
}
