using UnityEngine;

namespace Solverde
{
    /// <summary>Deixa copas e telhados translucidos enquanto o jogador passa por tras.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class FadeWhenHiding : MonoBehaviour
    {
        private const float MinAlpha = 0.42f, Rate = 4f, Margin = 0.6f;
        private SpriteRenderer sprite;
        private float alpha = 1f;

        private void Awake() => sprite = GetComponent<SpriteRenderer>();

        private void Update()
        {
            Transform player = PlayerController.Current;
            if (player == null || !sprite.isVisible && alpha >= 1f) return; // fora da tela nao ha o que esconder
            Vector3 p = player.position;
            Bounds b = sprite.bounds;
            bool hiding = p.y > transform.position.y + 0.125f && p.y < b.max.y - 0.75f && p.x > b.min.x + Margin && p.x < b.max.x - Margin;
            float next = Mathf.MoveTowards(alpha, hiding ? MinAlpha : 1f, Rate * Time.deltaTime);
            if (Mathf.Approximately(next, alpha)) return;
            alpha = next;
            sprite.color = new Color(1f, 1f, 1f, alpha);
        }
    }
}
