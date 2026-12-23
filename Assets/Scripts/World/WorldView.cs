using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Solverde
{
    /// <summary>
    /// Camera do jogo. O mundo e renderizado com 1 texel por pixel de arte (Pixel Perfect Camera) e mostrado por um RawImage.
    /// Zoom e acompanhamento suave escolhem qual parte dessa imagem aparece, por isso nunca borram a arte.
    /// </summary>
    [RequireComponent(typeof(Camera), typeof(PixelPerfectCamera))]
    [DefaultExecutionOrder(100)]
    public class WorldView : MonoBehaviour
    {
        public const int PixelsPerUnit = 32;
        /// <summary>Altura visivel em pixels de arte: afastado (padrao, 40% acima dos 540 da V2), intermediario e aproximado.</summary>
        public static readonly int[] Heights = { 756, 640, 540 };
        private const float SnapTolerance = 0.06f; // ajusta ate 6% quando isso da escala inteira na tela
        private const int Margin = 4;

        [SerializeField] private Transform target;
        [SerializeField] private RawImage output;
        [SerializeField] private float heightOffset = 0.75f;
        [SerializeField, Tooltip("Segundos para alcancar o jogador")] private float followTime = 0.14f;
        [SerializeField, Tooltip("Segundos da troca de zoom")] private float zoomTime = 0.16f;

        private Camera cam;
        private PixelPerfectCamera pixelPerfect;
        private RenderTexture texture;
        private Vector2 focus, focusVelocity;
        private float height, heightVelocity;
        private Vector2Int screen;
        private Rect view; // area visivel, em unidades do mundo

        public static WorldView Current { get; private set; }
        public int Level { get; private set; }
        public Rect View => view;
        /// <summary>Metade da altura visivel, equivalente ao Orthographic Size.</summary>
        public float VisibleOrthographicSize => view.height * 0.5f;

        public void Setup(Transform follow, RawImage image) { target = follow; output = image; }

        private void Awake()
        {
            Current = this;
            cam = GetComponent<Camera>();
            pixelPerfect = GetComponent<PixelPerfectCamera>();
        }

        private void Start() { focus = Focus(); height = TargetHeight(Level); Refresh(0f); }

        private void OnDestroy()
        {
            cam.targetTexture = null;
            if (texture != null) { texture.Release(); Destroy(texture); }
        }

        private float shaking, strength;
        /// <summary>Treme a imagem por um instante. O limite e a folga de pixels em volta da vista: nada fora do mapa aparece.</summary>
        public void Shake(float pixels, float seconds) { strength = Mathf.Min(pixels, Margin * 0.5f); shaking = seconds; }

        public void SetLevel(int level) => Level = Mathf.Clamp(level, 0, Heights.Length - 1);

        private void LateUpdate()
        {
            int scroll = GameInput.Zoom;
            if (scroll != 0) SetLevel(Level + scroll);
            Refresh(Time.deltaTime);
        }

        private Vector2 Focus() => (Vector2)target.position + Vector2.up * heightOffset;

        /// <summary>Altura visivel de um nivel nesta tela: nunca mais larga que o mapa e, quando esta perto, com escala inteira.</summary>
        public static float HeightFor(int level, int screenWidth, int screenHeight, int mapWidth, int mapHeight)
        {
            float h = Heights[level], exact = (float)screenHeight / Mathf.Max(1, Mathf.RoundToInt(screenHeight / h));
            if (Mathf.Abs(exact - h) <= h * SnapTolerance) h = exact;
            h = Mathf.Min(h, screenHeight); // nunca reduz a arte
            return Mathf.Min(h, mapHeight, mapWidth * (float)screenHeight / screenWidth);
        }

        private float TargetHeight(int level)
        {
            MapData map = WorldMap.Current.Data;
            return HeightFor(level, Screen.width, Screen.height, map.width * PixelsPerUnit, map.height * PixelsPerUnit);
        }

        private void Refresh(float delta)
        {
            if (target == null || WorldMap.Current == null || Screen.width < 1 || Screen.height < 1) return;
            bool resized = screen.x != Screen.width || screen.y != Screen.height;
            float far = TargetHeight(0), wanted = TargetHeight(Level), aspect = (float)Screen.width / Screen.height;
            if (resized) { screen = new Vector2Int(Screen.width, Screen.height); height = wanted; heightVelocity = 0f; Allocate(far, aspect); }

            if (delta > 0f)
            {
                height = Mathf.SmoothDamp(height, wanted, ref heightVelocity, zoomTime, Mathf.Infinity, delta);
                if (Mathf.Abs(height - wanted) < 0.25f) { height = wanted; heightVelocity = 0f; }
                focus = Vector2.SmoothDamp(focus, Focus(), ref focusVelocity, followTime, Mathf.Infinity, delta);
            }

            view = Fit(height / PixelsPerUnit, aspect);
            Rect full = Fit(far / PixelsPerUnit, aspect);
            Vector2 center = new Vector2(Snap(full.center.x), Snap(full.center.y));
            transform.position = new Vector3(center.x, center.y, -10f);

            Vector2 size = new Vector2(texture.width, texture.height) / PixelsPerUnit, corner = center - size * 0.5f;
            Vector2 tremor = Vector2.zero;
            if (shaking > 0f && delta > 0f) { shaking -= delta; tremor = new Vector2(Random.value < 0.5f ? -1f : 1f, Random.value < 0.5f ? -1f : 1f) * (strength / PixelsPerUnit); }
            output.uvRect = new Rect((view.x + tremor.x - corner.x) / size.x, (view.y + tremor.y - corner.y) / size.y, view.width / size.x, view.height / size.y);
        }

        /// <summary>Retangulo visivel centrado no foco e contido no mapa.</summary>
        private Rect Fit(float h, float aspect)
        {
            MapData map = WorldMap.Current.Data;
            float w = h * aspect, x = Mathf.Clamp(focus.x, w * 0.5f, Mathf.Max(w * 0.5f, map.width - w * 0.5f)), y = Mathf.Clamp(focus.y, Mathf.Min(-h * 0.5f, h * 0.5f - map.height), -h * 0.5f);
            return new Rect(x - w * 0.5f, y - h * 0.5f, w, h);
        }

        private void Allocate(float farHeight, float aspect)
        {
            int h = Even(farHeight) + Margin, w = Even(farHeight * aspect) + Margin;
            cam.targetTexture = null;
            if (texture != null) { texture.Release(); Destroy(texture); }
            texture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "Mundo", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            pixelPerfect.refResolutionX = w;
            pixelPerfect.refResolutionY = h;
            cam.targetTexture = texture;
            cam.orthographicSize = h * 0.5f / PixelsPerUnit;
            output.texture = texture;
        }

        private static int Even(float v) => Mathf.CeilToInt(v * 0.5f) * 2;
        private static float Snap(float v) => Mathf.Round(v * PixelsPerUnit) / PixelsPerUnit;

        public Vector2 ScreenToWorld(Vector2 p) => new Vector2(view.x + p.x / Screen.width * view.width, view.y + p.y / Screen.height * view.height);
        public Vector2 WorldToScreen(Vector2 p) => new Vector2((p.x - view.x) / view.width * Screen.width, (p.y - view.y) / view.height * Screen.height);
    }
}
