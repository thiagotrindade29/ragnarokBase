using System.Collections.Generic;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Habilidades dos monstros no mundo: a area marcada no chao, que enche ate a hora, e o efeito quando ela sai.</summary>
    public class MobEffects : MonoBehaviour
    {
        private const float BurstFps = 11f, Ripple = 0.055f;
        private const int LineSteps = 8;

        private readonly Dictionary<string, SpriteRenderer> shows = new Dictionary<string, SpriteRenderer>();
        private readonly Dictionary<Combatant, SpriteRenderer> warnings = new Dictionary<Combatant, SpriteRenderer>();
        private readonly List<Combatant> done = new List<Combatant>();
        private readonly List<(float at, System.Action play)> later = new List<(float, System.Action)>();

        private void OnEnable() { Combatant.AnyChannel += Warn; Combatant.AnyBlast += Burst; }
        private void OnDisable() { Combatant.AnyChannel -= Warn; Combatant.AnyBlast -= Burst; }

        private SpriteRenderer Show(string key, string layer, Vector2 at)
        {
            if (!shows.TryGetValue(key, out SpriteRenderer r))
            {
                var go = new GameObject("Efeito " + key);
                go.transform.SetParent(transform, false);
                r = shows[key] = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = SkillArt.Current.material;
                r.sortingLayerName = layer;
                r.sortingOrder = 5;
            }
            r.transform.position = at;
            r.gameObject.SetActive(true);
            return r;
        }

        private void Warn(Combatant who, MobSkill skill, Vector2 at)
        {
            if (skill.Area) warnings[who] = Show($"aviso {skill.id} {who.GetEntityId()}", Layers.LowPlants, at);
        }

        private void Burst(Combatant who, MobSkill skill, Vector2 at)
        {
            if (!skill.Line) { Burst(skill.id, "", at); if (skill.pull > 0f) WorldView.Current.Shake(2f, 0.3f); return; }
            // o corredor estoura de perto para longe
            var flat = new Vector2(who.Bearing.x, who.Bearing.y / Ground.Flat).normalized;
            int count = Mathf.Max(2, Mathf.CeilToInt(skill.length / skill.radius) - 1);
            for (int i = 0; i < count; i++)
            {
                float along = Mathf.Lerp(skill.radius, skill.length - skill.radius, i / (count - 1f));
                Vector2 spot = at + new Vector2(flat.x, flat.y * Ground.Flat) * along;
                string part = " " + i;
                later.Add((Time.time + i * Ripple, () => Burst(skill.id, part, spot)));
            }
            WorldView.Current.Shake(4f, 0.35f);
        }

        private void Burst(string skill, string part, Vector2 at)
        {
            MobSkillArt art = SkillArt.Current.Mob(skill);
            if (art.back.Length == 0) return;
            Play(skill + " atras" + part, art.back, Layers.LowPlants, at);
            Play(skill + " na frente" + part, art.front, Layers.Effects, at);
        }

        private void Play(string key, Sprite[] frames, string layer, Vector2 at)
        {
            SpriteRenderer r = Show(key, layer, at);
            if (!r.TryGetComponent(out SpriteLoop loop)) loop = r.gameObject.AddComponent<SpriteLoop>();
            loop.Setup(frames, BurstFps, false);
            r.sprite = frames[0];
            loop.Restart();
        }

        /// <summary>O aviso segue o preparo de quem conjura e some se ele cair antes.</summary>
        private void LateUpdate()
        {
            for (int i = later.Count - 1; i >= 0; i--) if (Time.time >= later[i].at) { System.Action play = later[i].play; later.RemoveAt(i); play(); }
            foreach (var w in warnings)
            {
                if (w.Key == null || w.Key.Channeling == null) { w.Value.gameObject.SetActive(false); done.Add(w.Key); continue; }
                MobSkill skill = w.Key.Channeling;
                if (skill.Line) { w.Value.sprite = Corridor(skill, w.Key.Bearing, Mathf.Min(LineSteps, 1 + (int)(w.Key.ChannelPart * LineSteps))); continue; }
                Sprite[] frames = SkillArt.Current.Mob(skill.id).warning;
                w.Value.sprite = frames[Mathf.Min(frames.Length - 1, (int)(w.Key.ChannelPart * frames.Length))];
            }
            foreach (Combatant c in done) warnings.Remove(c);
            done.Clear();
        }

        // ---------- aviso de corredor: vale em qualquer angulo, entao e pintado na hora, pixel a pixel, com a mesma conta da regra
        private static readonly Color32 Rim = new Color32(156, 53, 64, 255), Edge = new Color32(241, 160, 101, 255), Dash = new Color32(224, 115, 76, 220),
            Head = new Color32(251, 208, 143, 230), Fill = new Color32(197, 78, 67, 200), Thin = new Color32(197, 78, 67, 165), Rest = new Color32(197, 78, 67, 105), None = new Color32(0, 0, 0, 0);
        private Texture2D canvas;
        private Sprite corridor;
        private Color32[] paint;
        private (Vector2 way, int step) painted;

        private Sprite Corridor(MobSkill s, Vector2 way, int step)
        {
            if (corridor != null && painted == (way, step)) return corridor;
            painted = (way, step);
            const float unit = WorldView.PixelsPerUnit;
            int size = 2 * Mathf.CeilToInt((s.length + 0.2f) * unit), half = size / 2;
            if (canvas == null || canvas.width != size)
            {
                canvas = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                paint = new Color32[size * size];
                corridor = Sprite.Create(canvas, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), unit);
            }
            var flat = new Vector2(way.x, way.y / Ground.Flat).normalized;
            float full = s.length * step / LineSteps;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x - half + 0.5f) / unit, v = (y - half + 0.5f) / unit, off = (s.radius - Ground.Off(u, v, way.x, way.y, s.length, s.radius)) * unit, along = u * flat.x + v / Ground.Flat * flat.y;
                    paint[y * size + x] = off < 0f ? None : off < 1.4f ? Rim : off < 3f ? Edge : off < 7f && Mathf.Repeat(along + step * 0.08f, 0.5f) < 0.25f ? Dash : Mathf.Abs(along - full) < 0.045f ? Head : along < full ? (x + y) % 2 == 0 ? Fill : Thin : Rest;
                }
            canvas.SetPixels32(paint);
            canvas.Apply(false);
            return corridor;
        }

        private void OnDestroy() { if (corridor != null) Destroy(corridor); if (canvas != null) Destroy(canvas); }
    }
}
