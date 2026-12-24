using UnityEngine;

namespace Solverde
{
    /// <summary>
    /// Peso dos golpes, so na aparencia: o corpo avanca e volta, pisca branco e congela por um instante.
    /// A posicao de verdade nunca muda; durante o avanco quem aparece e uma copia do sprite.
    /// </summary>
    [DefaultExecutionOrder(200)] // depois do YSort e da camera
    public class BodyJolt : MonoBehaviour
    {
        public const float Distance = 0.25f, LungeTime = 0.15f, PauseTime = 0.04f, HardPauseTime = 0.07f, FlashTime = 0.045f;
        private const float Out = 0.4f; // parte do avanco gasta indo

        private SpriteRenderer body, twin, flash;
        private CharacterAnimator animator;
        private Vector2 toward;
        private float lungeAt = -1f, flashUntil, length;

        /// <summary>Deslocamento desenhado agora, em tiles.</summary>
        public Vector2 Offset { get; private set; }

        private void Awake() { body = GetComponent<SpriteRenderer>(); animator = GetComponent<CharacterAnimator>(); enabled = false; }

        /// <summary>Avanca para que a ponta do movimento caia no impacto, daqui a impactIn segundos.</summary>
        public void Lunge(Vector2 direction, float impactIn, float distance = Distance)
        {
            if (direction.sqrMagnitude < 1e-4f) return;
            toward = direction.normalized;
            length = distance;
            lungeAt = Time.time + impactIn - LungeTime * Out;
            enabled = true;
        }

        public void Struck(bool hard) { flashUntil = Time.time + FlashTime; enabled = true; Pause(hard); }

        public void Pause(bool hard)
        {
            float seconds = hard ? HardPauseTime : PauseTime;
            animator.Freeze(seconds);
            if (lungeAt >= 0f) lungeAt += seconds;
        }

        private void LateUpdate()
        {
            float t = (Time.time - lungeAt) / LungeTime;
            bool lunging = lungeAt >= 0f && t < 1f, flashing = Time.time < flashUntil;
            Vector2 at = !lunging || t <= 0f ? Vector2.zero : toward * (length * (t < Out ? t / Out : 1f - (t - Out) / (1f - Out)));
            Offset = new Vector2(Mathf.Round(at.x * WorldView.PixelsPerUnit), Mathf.Round(at.y * WorldView.PixelsPerUnit)) / WorldView.PixelsPerUnit;
            bool moved = Offset != Vector2.zero;
            if (moved) { twin ??= Silhouette.Child(transform, "Avanco"); Silhouette.Copy(body, twin, body.color, 0); twin.sharedMaterial = body.sharedMaterial; twin.transform.localPosition = Offset; }
            if (twin != null) twin.enabled = moved;
            body.forceRenderingOff = moved;
            if (flashing) { flash ??= Silhouette.Child(transform, "Clarao"); Silhouette.Copy(body, flash, new Color(1f, 1f, 1f, body.color.a * 0.85f), 1); flash.transform.localPosition = Offset; }
            if (flash != null) flash.enabled = flashing;
            if (!lunging) lungeAt = -1f;
            if (!lunging && !flashing) enabled = false;
        }

        private void OnDisable() { if (body != null) body.forceRenderingOff = false; if (twin != null) twin.enabled = false; if (flash != null) flash.enabled = false; Offset = Vector2.zero; }
    }

    /// <summary>Copias do recorte de um corpo, pintadas de uma cor.</summary>
    public static class Silhouette
    {
        public static SpriteRenderer Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = SkillArt.Current.silhouette;
            return r;
        }

        public static void Copy(SpriteRenderer from, SpriteRenderer to, Color color, int order)
        {
            to.sprite = from.sprite;
            to.flipX = from.flipX;
            to.sortingLayerID = from.sortingLayerID;
            to.sortingOrder = from.sortingOrder + order;
            to.color = color;
        }
    }
}
