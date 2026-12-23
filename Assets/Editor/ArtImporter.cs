using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Solverde.EditorTools
{
    /// <summary>Configura e fatia os PNGs de Assets/Sprites: filtro Point, sem compressao, 32 pixels por unidade.</summary>
    public class ArtImporter : AssetPostprocessor
    {
        public const string Root = "Assets/Sprites/";
        public const int PixelsPerUnit = 32;

        private void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(Root)) Configure((TextureImporter)assetImporter);
        }

        private static void Configure(TextureImporter t)
        {
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Multiple;
            t.spritePixelsPerUnit = PixelsPerUnit;
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.mipmapEnabled = false;
            t.alphaIsTransparency = true;
            t.npotScale = TextureImporterNPOTScale.None;
            t.maxTextureSize = 4096;
            var s = new TextureImporterSettings();
            t.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteExtrude = 0;
            s.spriteGenerateFallbackPhysicsOutline = false;
            t.SetTextureSettings(s);
        }

        /// <summary>Fatia em grade. Nomes: arquivo_indice, da esquerda para a direita e de cima para baixo.</summary>
        public static void Slice(string file, int cellW, int cellH, Vector2 pivot)
        {
            string path = Root + file;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new System.IO.FileNotFoundException("Arte ausente: " + path + ". Rode: node Tools/PixelForge/build.mjs");
            Configure(importer);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (cellW <= 0) { cellW = width; cellH = height; }

            string name = System.IO.Path.GetFileNameWithoutExtension(file);
            var rects = new List<SpriteRect>();
            int columns = width / cellW, rows = height / cellH;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    string id = name + "_" + (y * columns + x);
                    rects.Add(new SpriteRect { name = id, spriteID = StableId(path + id), rect = new Rect(x * cellW, height - (y + 1) * cellH, cellW, cellH), alignment = SpriteAlignment.Custom, pivot = pivot });
                }

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        /// <summary>Fatia uma folha pelo numero de colunas e linhas.</summary>
        public static void SliceGrid(string file, int columns, int rows, Vector2 pivot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Root + file);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            Slice(file, width / columns, height / rows, pivot);
        }

        private static GUID StableId(string key) // mesmo sprite, mesmo ID a cada importacao
        {
            using (MD5 md5 = MD5.Create())
                return new GUID(string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes(key)).Select(b => b.ToString("x2"))));
        }

        public static Sprite[] Load(string file)
        {
            string prefix = System.IO.Path.GetFileNameWithoutExtension(file) + "_";
            return AssetDatabase.LoadAllAssetsAtPath(Root + file).OfType<Sprite>().OrderBy(s => int.Parse(s.name.Substring(prefix.Length))).ToArray();
        }
    }
}
