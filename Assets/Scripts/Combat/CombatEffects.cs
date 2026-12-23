using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Faisca de impacto sobre quem recebe um golpe certeiro e coluna de luz ao subir de nivel.</summary>
    public class CombatEffects : MonoBehaviour
    {
        [SerializeField] private SpriteLoop[] sparks;
        [SerializeField] private SpriteLoop levelUp;
        private int next;

        public void Setup(SpriteLoop[] pool, SpriteLoop column) { sparks = pool; levelUp = column; }
        private void OnEnable() { Combatant.AnyStruck += Show; Progress.LeveledUp += levelUp.Restart; Progress.Promoted += levelUp.Restart; }
        private void OnDisable() { Combatant.AnyStruck -= Show; Progress.LeveledUp -= levelUp.Restart; Progress.Promoted -= levelUp.Restart; }

        private void Show(Combatant victim, HitResult hit)
        {
            if (!hit.Landed) return;
            SpriteLoop spark = sparks[next++ % sparks.Length];
            spark.transform.position = victim.Position + Vector2.up * (victim.Height * 0.5f);
            spark.Restart();
        }
    }
}
