using UnityEngine;

namespace Solverde
{
    /// <summary>Animacao em ciclo para cenario (agua, fogo, efeitos).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteLoop : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 7f;
        [SerializeField] private bool loop = true;
        private SpriteRenderer sprite;
        private float time;

        public void Setup(Sprite[] sprites, float rate, bool repeat) { frames = sprites; fps = rate; loop = repeat; }
        public void Restart() { time = 0f; gameObject.SetActive(true); }

        private void Awake() => sprite = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            time += Time.deltaTime;
            int index = Mathf.FloorToInt(time * fps);
            if (!loop && index >= frames.Length) { gameObject.SetActive(false); return; }
            sprite.sprite = frames[index % frames.Length];
        }
    }
}
