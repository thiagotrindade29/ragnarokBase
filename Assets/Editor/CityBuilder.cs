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
    /// Monta as cenas da cidade e do campo a partir de Resources/Maps: tiles, paletas, prefabs, personagens, luz e camera.
    /// Menu: Solverde > Montar mapas. Roda sozinho na primeira abertura do projeto.
    /// Atencao: remonta as cenas do zero; ajustes manuais devem ir para outra cena ou para Tools/PixelForge (map.mjs, field.mjs).
    /// </summary>
    public static class CityBuilder
    {
        /// <summary>Mapas do jogo; o primeiro e a cena inicial.</summary>
        private static readonly string[] MapIds = { "solverde", "campos_do_sul", "minas_de_solverde" };
        private static string MapPath(string id) => "Assets/Resources/Maps/" + id + ".json";
        private static MapData LoadMap(string id) => MapData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath(id)));
        private static string ScenePath(MapData map) => "Assets/Scenes/" + map.scene + ".unity";
        public static string[] ScenePaths => MapIds.Select(id => ScenePath(LoadMap(id))).ToArray();
        private static readonly string[] Terrain = { "cobble", "dirt", "flag", "grass", "decals", "curb", "sun", "water" };

        [InitializeOnLoadMethod]
        private static void FirstOpen()
        {
            if (Application.isBatchMode || Directory.Exists("Assets/Scenes")) return;
            EditorApplication.delayCall += () => { if (!Directory.Exists("Assets/Scenes") && !EditorApplication.isPlayingOrWillChangePlaymode) Build(); };
        }

        [MenuItem("Solverde/Montar mapas")]
        private static void BuildFromMenu()
        {
            if (Directory.Exists("Assets/Scenes") && !EditorUtility.DisplayDialog("Solverde", "As cenas dos mapas serao remontadas do zero e ajustes manuais nelas serao perdidos.", "Remontar", "Cancelar")) return;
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

                AssetDatabase.Refresh();
                shadow.SetColor("_ShadowColor", new Color(0.149f, 0.11f, 0.29f, LoadMap(MapIds[0]).shadowAlpha));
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

                BuildItemArt();
                BuildSkillArt();
                Progress("Montando as cenas", 0.85f);
                var propPaths = props.ToDictionary(p => p.Key, p => AssetDatabase.GetAssetPath(p.Value));
                var castPaths = cast.ToDictionary(p => p.Key, p => AssetDatabase.GetAssetPath(p.Value));
                foreach (string id in MapIds.Reverse()) BuildScene(id, propPaths, castPaths); // termina com a cidade aberta
                EditorBuildSettings.scenes = ScenePaths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
                AssetDatabase.SaveAssets();
                Debug.Log("Solverde: mapas montados em " + string.Join(", ", ScenePaths) + ". Pressione Play.");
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
                ArtImporter.Slice("Effects/hit_spark.png", 40, 40, center);
                ArtImporter.Slice("Effects/level_up.png", 64, 96, new Vector2(0.5f, 12f / 96f));
                ArtImporter.Slice("Effects/exit_marker.png", 104, 64, new Vector2(0.5f, 18f / 64f));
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
        private const int WaterFrames = 4;
        private const float WaterFps = 5f;
        private static void BuildTiles(string name)
        {
            Directory.CreateDirectory("Assets/Tilemaps");
            string path = "Assets/Tilemaps/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            Sprite[] sprites = ArtImporter.Load("Tiles/tiles_" + name + ".png");
            int frames = name == "water" ? WaterFrames : 1, count = sprites.Length / frames; // os quadros da agua ficam empilhados na mesma folha
            var tiles = new TileBase[count];
            for (int i = 0; i < count; i++)
            {
                Tile tile = frames > 1 ? ScriptableObject.CreateInstance<LoopTile>() : ScriptableObject.CreateInstance<Tile>();
                if (tile is LoopTile loop) loop.Setup(Enumerable.Range(0, frames).Select(f => sprites[i + f * count]).ToArray(), WaterFps);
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
                // arbustos e mudas mais altos que meio personagem tambem escondem quem passa atras
                bool plant = o.id.StartsWith("bush_") || o.id.StartsWith("tree_");
                if (!o.flat && !o.upper && o.h >= (plant ? 56 : 90)) go.AddComponent<FadeWhenHiding>();
                if (o.frames > 1) go.AddComponent<SpriteLoop>().Setup(sprites, o.id == "windmill" ? 5f : 7f, true);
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
                    var tint = new Color(1f, 0.84f, 0.51f);
                    if (!string.IsNullOrEmpty(o.glow)) ColorUtility.TryParseHtmlString("#" + o.glow, out tint);
                    Light2D light = ProjectSetup.Light(lamp, Light2D.LightType.Point, tint, o.reach > 0f ? 0.9f : 0.5f);
                    light.pointLightInnerRadius = 0.2f;
                    light.pointLightOuterRadius = o.reach > 0f ? o.reach : 2f;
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
        private static void BuildItemArt()
        {
            const string path = "Assets/Resources/Data/ItemArt.asset";
            ArtImporter.Slice("Items/items.png", 24, 24, new Vector2(0.5f, 4f / 24f));
            ArtImporter.Slice("Items/coin.png", 0, 0, new Vector2(0.5f, 0.5f));
            var art = AssetDatabase.LoadAssetAtPath<ItemArt>(path);
            if (art == null) { art = ScriptableObject.CreateInstance<ItemArt>(); AssetDatabase.CreateAsset(art, path); }
            art.ids = GameData.Load().Items.Select(i => i.id).ToArray();
            art.icons = ArtImporter.Load("Items/items.png");
            ArtImporter.Slice("Items/halo.png", 0, 0, new Vector2(0.5f, 0.5f));
            art.halo = ArtImporter.Load("Items/halo.png")[0];
            art.coin = ArtImporter.Load("Items/coin.png")[0];
            art.material = ProjectSetup.Material("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (art.ids.Length != art.icons.Length) throw new System.InvalidOperationException("Icones desatualizados. Rode: node Tools/PixelForge/items.mjs");
            EditorUtility.SetDirty(art);
        }

        /// <summary>Icones e efeitos das habilidades. As cenas nao guardam nada disso: da para atualizar so este arquivo.</summary>
        [MenuItem("Solverde/Atualizar arte das habilidades")]
        public static void BuildSkillArt()
        {
            const string path = "Assets/Resources/Data/SkillArt.asset";
            AssetDatabase.Refresh();
            var center = new Vector2(0.5f, 0.5f);
            ArtImporter.Slice("Skills/skills.png", 24, 24, center);
            ArtImporter.Slice("Skills/slash.png", 72, 72, center);
            ArtImporter.Slice("Skills/spin.png", 136, 112, center);
            ArtImporter.Slice("Skills/ward.png", 80, 90, center);
            ArtImporter.Slice("Skills/shout.png", 288, 232, center);
            foreach ((string file, int w, int h) in new[] { ("arc", 56, 56), ("ring", 96, 78), ("rise", 72, 88), ("stars", 48, 22), ("mark", 24, 24), ("arrow", 32, 32), ("aim", 96, 96) }) ArtImporter.Slice($"Skills/{file}.png", w, h, center);
            MonsterData[] beasts = CombatData.Load().monsters;
            var mobs = beasts.Where(m => m.skills != null).SelectMany(m => m.skills).ToArray();
            var venoms = beasts.Select(m => m.Venom).Where(v => v != null).ToArray(); // so tem icone
            ArtImporter.Slice("Skills/mob_icons.png", 24, 24, center);
            foreach (var s in mobs) ArtImporter.SliceGrid($"Skills/mob_{s.id}.png", 8, 3, center);
            var art = AssetDatabase.LoadAssetAtPath<SkillArt>(path);
            if (art == null) { art = ScriptableObject.CreateInstance<SkillArt>(); AssetDatabase.CreateAsset(art, path); }
            art.ids = GameData.Load().Skills.Select(s => s.id).ToArray();
            art.icons = ArtImporter.Load("Skills/skills.png");
            art.slash = ArtImporter.Load("Skills/slash.png");
            art.spin = ArtImporter.Load("Skills/spin.png");
            art.ward = ArtImporter.Load("Skills/ward.png");
            art.shout = ArtImporter.Load("Skills/shout.png");
            art.arc = ArtImporter.Load("Skills/arc.png");
            art.ring = ArtImporter.Load("Skills/ring.png");
            art.rise = ArtImporter.Load("Skills/rise.png");
            art.stars = ArtImporter.Load("Skills/stars.png");
            art.mark = ArtImporter.Load("Skills/mark.png");
            art.arrow = ArtImporter.Load("Skills/arrow.png");
            art.aim = ArtImporter.Load("Skills/aim.png");
            art.silhouette = ProjectSetup.Material("Silhueta", "Ardelume/Silhueta");
            Sprite[] faces = ArtImporter.Load("Skills/mob_icons.png");
            art.mobs = mobs.Select((s, i) => { Sprite[] all = ArtImporter.Load($"Skills/mob_{s.id}.png"); return new MobSkillArt { id = s.id, icon = faces[i], warning = all.Take(8).ToArray(), back = all.Skip(8).Take(8).ToArray(), front = all.Skip(16).ToArray() }; }).ToArray();
            art.mobs = art.mobs.Concat(venoms.Select((v, i) => new MobSkillArt { id = v.id, icon = faces[mobs.Length + i], warning = new Sprite[0], back = new Sprite[0], front = new Sprite[0] })).ToArray();
            art.material = ProjectSetup.Material("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (art.ids.Length != art.icons.Length) throw new System.InvalidOperationException("Icones desatualizados. Rode: node Tools/PixelForge/skills.mjs");
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssetIfDirty(art);
        }

        private static void BuildScene(string mapId, Dictionary<string, string> propPaths, Dictionary<string, string> castPaths)
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // criar a cena descarrega assets sem uso: tudo que ela referencia e lido do disco daqui em diante
            TileBase[][] tiles = Terrain.Select(LoadTiles).ToArray();
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath(mapId));
            MapData map = MapData.Parse(json);
            var props = propPaths.ToDictionary(p => p.Key, p => AssetDatabase.LoadAssetAtPath<GameObject>(p.Value));
            var cast = castPaths.ToDictionary(p => p.Key, p => AssetDatabase.LoadAssetAtPath<GameObject>(p.Value));
            Material lit = ProjectSetup.Material("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            var world = new GameObject("Mundo");
            world.AddComponent<WorldMap>().SetMap(json);

            GameObject terrain = Child(world, "Terrenos");
            terrain.AddComponent<Grid>();
            if (!string.IsNullOrEmpty(map.backdrop)) Backdrop(terrain, map, lit);
            else
            {
            Layer(terrain, "Piso", Layers.Ground, 0, map, map.ground, tiles[0], lit);
            Layer(terrain, "Caminhos", Layers.Paths, 0, map, map.dirt, tiles[1], lit);
            Layer(terrain, "Lajes", Layers.Paths, 1, map, map.flag, tiles[2], lit);
            Layer(terrain, "Guias", Layers.Paths, 2, map, map.curb, tiles[5], lit);
            if (map.HasWater) Layer(terrain, "Rio", Layers.Paths, 3, map, map.water, tiles[7], lit);
            Layer(terrain, "Grama", Layers.LowPlants, -1, map, map.grass, tiles[3], lit);
            Layer(terrain, "Luz na grama", Layers.LowPlants, 0, map, map.sun, tiles[6], lit);
            Layer(terrain, "Vegetacao baixa", Layers.LowPlants, 1, map, map.decals, tiles[4], lit);
            }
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

            GameObject player = Place(cast["guerreiro"], people, map.ToWorld(map.spawnX, map.spawnY));
            player.name = "Jogador";
            var hud = new GameObject("Interface").AddComponent<Hud>();
            hud.SetPlayer(player.transform);
            player.AddComponent<Combatant>();
            player.AddComponent<PlayerController>().Setup(loop, hud);
            RuntimeAnimatorController Look(string id) => cast[id].GetComponent<Animator>().runtimeAnimatorController;
            player.AddComponent<PlayerLook>().Setup(Look("aprendiz"), Look("aprendiz_escudo"), Look("guerreiro"), Look("guerreiro_escudo"), Look("arqueiro"), Look("hero"));

            GameObject effects = Child(world, "Efeitos de combate");
            Sprite[] spark = ArtImporter.Load("Effects/hit_spark.png");
            var pool = new SpriteLoop[8];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = Child(effects, "Faisca " + (i + 1));
                AddSprite(go, spark[0], ProjectSetup.Material("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default"), Layers.Effects);
                pool[i] = go.AddComponent<SpriteLoop>();
                pool[i].Setup(spark, 16f, false);
                go.SetActive(false);
            }
            Sprite[] column = ArtImporter.Load("Effects/level_up.png");
            GameObject levelUp = Child(player, "Subida de nivel");
            AddSprite(levelUp, column[0], ProjectSetup.Material("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default"), Layers.Effects);
            var rise = levelUp.AddComponent<SpriteLoop>();
            rise.Setup(column, 11f, false);
            levelUp.SetActive(false);
            effects.AddComponent<CombatEffects>().Setup(pool, rise);

            Transform exits = Child(world, "Saidas").transform;
            Sprite[] ring = ArtImporter.Load("Effects/exit_marker.png");
            foreach (MapExitData e in map.exits)
            {
                GameObject go = Child(exits.gameObject, e.to);
                go.transform.position = map.ToWorld(e.x + e.w / 2f, e.y + e.h / 2f);
                AddSprite(go, ring[0], ProjectSetup.Material("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default"), Layers.LowPlants).sortingOrder = 4;
                go.AddComponent<SpriteLoop>().Setup(ring, 8f, true);
                var exit = go.AddComponent<MapExit>();
                exit.scene = e.to; exit.label = e.label; exit.arrival = new Vector2(e.toX, e.toY); exit.facing = e.toDir;
                exit.level = e.level; exit.slain = e.slain; exit.refusal = e.refusal;
                exit.area = new Rect(e.x / map.tile, -(e.y + e.h) / map.tile, e.w / map.tile, e.h / map.tile);
            }

            Transform areas = Child(world, "Areas de monstros").transform;
            CombatData beasts = CombatData.Load();
            foreach (MapZone z in map.zones)
            {
                GameObject go = Child(areas.gameObject, z.id);
                go.transform.position = map.ToWorld(z.x + z.w / 2f, z.y + z.h / 2f);
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(z.w, z.h) / map.tile;
                var area = go.AddComponent<MonsterArea>();
                area.areaId = z.id; area.monsterId = z.monster; area.maxAlive = z.max;
                // desenho proprio ainda nao aprovado: usa o que o monstro indica em look
                area.prefab = cast.TryGetValue(z.monster, out GameObject own) ? own : cast[beasts.Monster(z.monster).look];
            }

            ProjectSetup.Light(new GameObject("Luz global"), Light2D.LightType.Global, new Color(map.ambient[0] / 255f, map.ambient[1] / 255f, map.ambient[2] / 255f), 1f);
            if (map.torch > 0f)
            {
                GameObject torch = Child(player, "Lanterna");
                torch.transform.localPosition = new Vector3(0f, 0.7f);
                Light2D glow = ProjectSetup.Light(torch, Light2D.LightType.Point, new Color(1f, 0.86f, 0.66f), 0.55f);
                glow.pointLightInnerRadius = 1f;
                glow.pointLightOuterRadius = map.torch;
            }
            Camera(player.transform);

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath(map));
        }

        /// <summary>Chao de caverna: a imagem inteira, em pedacos que cabem na placa de video, do canto de cima a esquerda.</summary>
        private static void Backdrop(GameObject terrain, MapData map, Material lit)
        {
            const int w = 704, h = 768; // cabem um numero inteiro de vezes no mapa de 110 x 96
            ArtImporter.Slice(map.backdrop, w, h, new Vector2(0f, 1f));
            int columns = map.width * map.tile / w, i = 0;
            foreach (Sprite s in ArtImporter.Load(map.backdrop))
            {
                GameObject go = Child(terrain, "Chao " + (i + 1));
                go.transform.position = new Vector3(i % columns * w, -(i / columns) * h) / map.tile;
                AddSprite(go, s, lit, Layers.Ground);
                i++;
            }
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
                    if (map.collision[y][x] != '0') tilemap.SetTile(new Vector3Int(x, -1 - y, 0), tile);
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
