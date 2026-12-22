using UnityEngine;

namespace Solverde
{
    /// <summary>Ordena o sprite pela linha dos pes: quem esta mais ao sul aparece na frente.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class YSort : MonoBehaviour
    {
        [SerializeField, Tooltip("Ligue somente em quem se move.")] private bool dynamic;
        private SpriteRenderer sprite;

        public bool Dynamic { set => dynamic = value; }
        public static int OrderFor(float worldY) => Mathf.Clamp(Mathf.RoundToInt(-worldY * 16f), short.MinValue, short.MaxValue);

        public void Apply()
        {
            if (sprite == null) sprite = GetComponent<SpriteRenderer>();
            sprite.sortingOrder = OrderFor(transform.position.y);
        }

        private void Start() { Apply(); enabled = dynamic; }
        private void LateUpdate() => Apply();
    }
}
