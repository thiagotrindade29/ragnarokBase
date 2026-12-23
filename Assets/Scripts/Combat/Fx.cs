using System.Collections.Generic;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>
    /// Efeitos curtos de 4 quadros, reaproveitaveis: arco de corte, onda no chao e brilho que sobe.
    /// A arte e clara e neutra; a cor vem de quem pede. As pecas sao recicladas.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        public static readonly Color Gold = new Color32(255, 222, 120, 255), Green = new Color32(150, 236, 130, 255), Red = new Color32(255, 96, 82, 255), Steel = new Color32(226, 236, 248, 255);
        private const float Fps = 15f;

        private class Piece { public SpriteRenderer look; public Sprite[] frames; public float age; public Transform follow; public Vector2 offset; }
        private readonly List<Piece> pieces = new List<Piece>();

        public static Fx Current { get; private set; }

        private void Awake() => Current = this;
        private void OnEnable() { Combatant.AnyPulsed += Pulse; Progress.ClassLeveledUp += Lesson; Progress.Promoted += Promotion; }
        private void OnDisable() { Combatant.AnyPulsed -= Pulse; Progress.ClassLeveledUp -= Lesson; Progress.Promoted -= Promotion; }

        /// <summary>Corte sobre o alvo, virado para o lado de quem bate.</summary>
        public void Arc(Vector2 from, Vector2 at, Color tint) => Play(SkillArt.Current.arc, at, Layers.Effects, tint, at.x < from.x, at.y > from.y);
        /// <summary>Onda que se abre no chao, sob os pes.</summary>
        public void Ring(Vector2 at, Color tint, float delay = 0f) => Play(SkillArt.Current.ring, at, Layers.LowPlants, tint, false, false, delay);
        /// <summary>Brilho que sobe em volta do corpo e o acompanha.</summary>
        public void Rise(Transform body, Color tint) => Play(SkillArt.Current.rise, new Vector2(0f, 1.1f), Layers.Effects, tint, false, false, 0f, body);

        private void Play(Sprite[] frames, Vector2 at, string layer, Color tint, bool flipX, bool flipY, float delay = 0f, Transform follow = null)
        {
            Piece p = pieces.Find(q => q.frames == null);
            if (p == null)
            {
                var go = new GameObject("Efeito curto " + (pieces.Count + 1));
                p = new Piece { look = go.AddComponent<SpriteRenderer>() };
                p.look.sharedMaterial = SkillArt.Current.material;
                pieces.Add(p);
            }
            p.frames = frames; p.age = -delay; p.follow = follow; p.offset = at;
            p.look.sortingLayerName = layer; p.look.sortingOrder = 6; p.look.color = tint; p.look.flipX = flipX; p.look.flipY = flipY;
            p.look.sprite = frames[0];
            Place(p);
            p.look.enabled = delay <= 0f;
        }

        private static void Place(Piece p) => p.look.transform.position = p.follow != null ? (Vector2)p.follow.position + p.offset : p.offset;

        private void LateUpdate()
        {
            foreach (Piece p in pieces)
            {
                if (p.frames == null) continue;
                p.age += Time.deltaTime;
                int i = Mathf.FloorToInt(p.age * Fps);
                if (i >= p.frames.Length) { p.frames = null; p.look.enabled = false; continue; }
                p.look.enabled = i >= 0;
                if (i >= 0) p.look.sprite = p.frames[i];
                Place(p);
            }
        }

        private void Pulse(Combatant who, int amount) { if (amount > 0) Ring(who.Position, new Color(Green.r, Green.g, Green.b, 0.75f)); }
        private void Lesson() { Combatant hero = PlayerController.Body; Rise(hero.transform, Gold); Ring(hero.Position, Gold); }
        private void Promotion()
        {
            Combatant hero = PlayerController.Body;
            Rise(hero.transform, Gold);
            for (int i = 0; i < 4; i++) Ring(hero.Position, i % 2 == 0 ? Gold : Steel, i * 0.14f);
            WorldView.Current.Shake(2f, 0.3f);
        }
    }
}
