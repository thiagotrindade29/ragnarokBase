using UnityEngine;
using UnityEngine.Tilemaps;

namespace Solverde
{
    /// <summary>Tile com quadros em ciclo (agua do rio). A animacao e feita pelo proprio Tilemap, sem script por quadro.</summary>
    public class LoopTile : Tile
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 5f;

        public void Setup(Sprite[] sprites, float rate) { frames = sprites; fps = rate; }

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
        {
            if (frames == null || frames.Length < 2) return false;
            data.animatedSprites = frames;
            data.animationSpeed = fps;
            data.animationStartTime = 0f;
            return true;
        }
    }
}
