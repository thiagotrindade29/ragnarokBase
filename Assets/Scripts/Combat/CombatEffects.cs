using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Faisca de impacto sobre quem recebe um golpe certeiro.</summary>
    public class CombatEffects : MonoBehaviour
    {
        [SerializeField] private SpriteLoop[] sparks;
        private int next;

        public void Setup(SpriteLoop[] pool) => sparks = pool;
        private void OnEnable() => Combatant.AnyStruck += Show;
        private void OnDisable() => Combatant.AnyStruck -= Show;

        private void Show(Combatant victim, HitResult hit)
        {
            if (!hit.Landed) return;
            SpriteLoop spark = sparks[next++ % sparks.Length];
            spark.transform.position = victim.Position + Vector2.up * (victim.Height * 0.5f);
            spark.Restart();
        }
    }
}
