using System;
using System.Collections.Generic;
using UnityEngine;

namespace Solverde
{
    /// <summary>Flechas em voo, so na aparencia: o tiro ja foi resolvido quando elas saem. As pecas sao recicladas.</summary>
    public class Arrows : MonoBehaviour
    {
        /// <summary>Tiles por segundo, limites do voo em segundos e altura da curva em tiles.</summary>
        public const float Speed = 22f, Shortest = 0.12f, Longest = 0.35f, Bend = 0.15f;
        private const float DropTime = 0.22f, DropHeight = 5f, StuckTime = 0.35f;
        private const int Directions = 16, Ghosts = 3;

        private class Flight
        {
            public SpriteRenderer look; public SpriteRenderer[] ghosts;
            public bool busy, landed; public Vector2 from, to; public float start, time, stay; public bool trail; public Color tint; public Func<Vector2> target; public Action arrive;
        }
        private readonly List<Flight> flights = new List<Flight>();

        public static Arrows Current { get; private set; }
        /// <summary>Quantas estao no ar agora.</summary>
        public int Flying { get { int n = 0; foreach (Flight f in flights) if (f.busy && !f.landed) n++; return n; } }

        private void Awake() => Current = this;

        /// <summary>Voa ate o alvo, mesmo que ele ande, e avisa ao chegar.</summary>
        public void Fly(Vector2 from, Func<Vector2> target, Action arrive, float delay = 0f, Color? trail = null)
        {
            Vector2 to = target();
            Launch(from, to, Mathf.Clamp(Vector2.Distance(from, to) / Speed, Shortest, Longest), delay, 0f, trail, target, arrive);
        }

        /// <summary>Cai do alto em um ponto do chao e fica fincada por um instante.</summary>
        public void Drop(Vector2 at, float delay, Action arrive = null) => Launch(at + Vector2.up * DropHeight, at, DropTime, delay, StuckTime, null, null, arrive);

        private void Launch(Vector2 from, Vector2 to, float time, float delay, float stay, Color? trail, Func<Vector2> target, Action arrive)
        {
            Flight f = flights.Find(q => !q.busy);
            if (f == null)
            {
                f = new Flight { look = Piece("Flecha " + (flights.Count + 1), 7), ghosts = new SpriteRenderer[Ghosts] };
                for (int i = 0; i < Ghosts; i++) f.ghosts[i] = Piece("Rastro de flecha", 6);
                flights.Add(f);
            }
            f.busy = true; f.landed = false; f.from = from; f.to = to; f.start = Time.time + delay; f.time = time; f.stay = stay; f.target = target; f.arrive = arrive;
            f.trail = trail.HasValue; f.tint = trail ?? Color.white;
        }

        private static SpriteRenderer Piece(string name, int order)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.sharedMaterial = SkillArt.Current.material;
            r.sortingLayerName = Layers.Effects;
            r.sortingOrder = order;
            r.enabled = false;
            return r;
        }

        private static Sprite Facing(Vector2 d) => SkillArt.Current.arrow[(Mathf.RoundToInt(Mathf.Atan2(d.y, d.x) / (2f * Mathf.PI) * Directions) + Directions) % Directions];

        private void LateUpdate()
        {
            for (int i = 0; i < flights.Count; i++)
            {
                Flight f = flights[i];
                if (!f.busy) continue;
                float t = (Time.time - f.start) / f.time;
                if (f.target != null && !f.landed) f.to = f.target();
                Vector2 way = f.to - f.from;
                bool flying = t >= 0f && t < 1f;
                f.look.enabled = flying || t >= 1f && f.stay > 0f;
                if (f.look.enabled)
                {
                    f.look.sprite = Facing(way);
                    f.look.transform.position = At(f, Mathf.Min(t, 1f));
                }
                for (int g = 0; g < Ghosts; g++)
                {
                    float back = t - (g + 1) * 0.13f;
                    f.ghosts[g].enabled = f.trail && flying && back > 0f;
                    if (!f.ghosts[g].enabled) continue;
                    f.ghosts[g].sprite = f.look.sprite;
                    f.ghosts[g].transform.position = At(f, back);
                    f.ghosts[g].color = new Color(f.tint.r, f.tint.g, f.tint.b, 0.6f - g * 0.17f);
                }
                if (t < 1f) continue;
                if (!f.landed) { f.landed = true; Action now = f.arrive; f.arrive = null; now?.Invoke(); }
                if (Time.time >= f.start + f.time + f.stay) { f.busy = false; f.look.enabled = false; f.target = null; }
            }
        }

        private static Vector2 At(Flight f, float t) => Vector2.Lerp(f.from, f.to, t) + (f.target != null ? Vector2.up * (Mathf.Sin(t * Mathf.PI) * Bend) : Vector2.zero);
    }
}
