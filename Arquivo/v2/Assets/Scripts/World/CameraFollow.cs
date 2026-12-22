using UnityEngine;

namespace Solverde
{
    /// <summary>Camera ortografica de angulo e zoom fixos: segue o jogador, alinhada ao pixel e limitada ao mapa.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float pixelsPerUnit = 32f;
        [SerializeField] private float heightOffset = 0.75f;
        private Camera cam;

        public void SetTarget(Transform t) => target = t;
        private void Awake() => cam = GetComponent<Camera>();

        private void LateUpdate()
        {
            if (target == null || WorldMap.Current == null) return;
            MapData map = WorldMap.Current.Data;
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            float x = Limit(target.position.x, halfW, map.width - halfW);
            float y = Limit(target.position.y + heightOffset, -map.height + halfH, -halfH);
            transform.position = new Vector3(Snap(x), Snap(y), -10f);
        }

        private static float Limit(float v, float min, float max) => min > max ? (min + max) * 0.5f : Mathf.Clamp(v, min, max);
        private float Snap(float v) => Mathf.Round(v * pixelsPerUnit) / pixelsPerUnit;
    }
}
