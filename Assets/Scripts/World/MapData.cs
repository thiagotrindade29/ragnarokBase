using System;
using UnityEngine;

namespace Solverde
{
    // Espelham os JSONs gerados por Tools/PixelForge (coordenadas em pixels, Y para baixo).
    [Serializable] public class MapObject { public string id; public int x, y; }
    [Serializable] public class MapNpc { public string sprite, name, sign; public int x, y, dir; public float wander; public string[] lines; }
    [Serializable] public class MapZone { public string id, monster; public int x, y, w, h, max; }
    [Serializable] public class MapExitData { public string to, label; public float x, y, w, h, toX, toY; public int toDir;
        /// <summary>Passagem guardada: nivel exigido ou chefe ja vencido, e o aviso para quem ainda nao pode.</summary>
        public int level; public string slain, refusal; }

    [Serializable]
    public class MapData
    {
        public string id, name, scene;
        public int width, height, tile, mosaicX, mosaicY, spawnX, spawnY, collisionCell;
        public int[] ground, dirt, flag, curb, water, grass, sun, decals;
        public int[] ambient;
        /// <summary>Chao pintado inteiro numa imagem (Sprites/), no lugar dos tiles. As cavernas usam.</summary>
        public string backdrop;
        /// <summary>Lugar escuro: alcance, em tiles, da luz que acompanha o jogador. 0 = nao precisa.</summary>
        public float torch;
        public float shadowAlpha, glow;
        public MapObject[] objects;
        public MapNpc[] npcs;
        public MapZone[] zones;
        public MapExitData[] exits;
        public string[] collision;

        public static MapData Parse(TextAsset json) => JsonUtility.FromJson<MapData>(json.text);
        public bool HasWater => water != null && water.Length > 0;
        public Vector3 ToWorld(float px, float py) => new Vector3(px / tile, -py / tile, 0f);
    }

    [Serializable]
    public class ObjectMeta
    {
        public string id, file, shadow;
        public int w, h, ax, ay, frames, sw, sh, sax, say, colW, colH, lightX, lightY;
        public bool upper, flat;
        /// <summary>Cor (RRGGBB) e alcance em tiles da luz; vazio = lampiao comum.</summary>
        public string glow;
        public float reach;
    }
    [Serializable] public class ObjectMetaList { public ObjectMeta[] objects; }

    [Serializable] public class AnimMeta { public string name, file; public int frames; public float fps; public bool loop; }
    [Serializable] public class CharacterMeta { public string id; public int fw, fh, ax, ay; public AnimMeta[] anims; }
    [Serializable] public class CharacterMetaList { public CharacterMeta[] characters; }
}
