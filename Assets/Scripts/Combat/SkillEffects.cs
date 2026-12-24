using System.Collections.Generic;
using System.Linq;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Mostra as habilidades no mundo: rastros, ondas, posturas em volta do corpo e marcas sobre os monstros.</summary>
    public class SkillEffects : MonoBehaviour
    {
        private readonly Dictionary<string, SpriteLoop> shows = new Dictionary<string, SpriteLoop>();

        private void OnEnable() { Combatant.AnyCast += Show; Combatant.AnyStruck += Slash; }
        private void OnDisable() { Combatant.AnyCast -= Show; Combatant.AnyStruck -= Slash; }

        private int castFrame = -1; // o golpe deste quadro ja tem efeito proprio

        /// <summary>Golpe comum do jogador: um corte claro sobre o alvo.</summary>
        private void Slash(Combatant victim, HitResult hit)
        {
            Combatant hero = PlayerController.Body;
            if (!hit.Landed || victim.LastAttacker != hero || Time.frameCount == castFrame || hero.Fighter.Stats.Ranged) return;
            Fx.Current.Arc(hero.Position, victim.Position + Vector2.up * (victim.Height * 0.5f), hit.Critical ? Fx.Gold : Fx.Steel);
        }

        private SpriteLoop Loop(string use, Sprite[] frames, float fps, bool repeat, string layer)
        {
            if (shows.TryGetValue(use, out SpriteLoop known)) return known;
            var go = new GameObject("Efeito " + use);
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = frames[0];
            r.sharedMaterial = SkillArt.Current.material;
            r.sortingLayerName = layer;
            var loop = go.AddComponent<SpriteLoop>();
            loop.Setup(frames, fps, repeat);
            return shows[use] = loop;
        }

        /// <summary>Chamado no momento do impacto.</summary>
        private void Show(Combatant who, SkillDef skill, Combatant target)
        {
            SkillArt art = SkillArt.Current;
            Vector2 at = who.Position + Vector2.up * 0.35f;
            SpriteLoop loop = null;
            castFrame = Time.frameCount;
            switch (skill.use)
            {
                case SkillUse.Strike:
                    loop = Loop(skill.use, art.slash, 18f, false, Layers.Effects);
                    at = target.Position + Vector2.up * (target.Height * 0.5f);
                    loop.GetComponent<SpriteRenderer>().flipX = target.Position.x < who.Position.x;
                    Fx.Current.Ring(target.Position, Fx.Gold);
                    WorldView.Current.Shake(2f, 0.14f);
                    break;
                case SkillUse.Spin: loop = Loop(skill.use, art.spin, 16f, false, Layers.Effects); break;
                case SkillUse.Shout: loop = Loop(skill.use, art.shout, 14f, false, Layers.LowPlants); loop.GetComponent<SpriteRenderer>().sortingOrder = 5; break;
                case SkillUse.Dare:
                    for (int i = 0; i < 4; i++) Fx.Current.Ring(Vector2.Lerp(who.Position, target.Position, i / 3f), Fx.Red, i * 0.07f);
                    break;
                case SkillUse.Craft: Fx.Current.Rise(who.transform, Fx.Steel); break;
                case SkillUse.Mend: Fx.Current.Rise(who.transform, Fx.Green); break;
                case SkillUse.Stance when Progress.Hero.Skills.Current(skill)?.haste > 0f: Fx.Current.Rise(who.transform, Fx.Green); Fx.Current.Ring(who.Position, Fx.Green); break;
                case SkillUse.Stance when Progress.Hero.Skills.Current(skill)?.guard <= 0f: Fx.Current.Rise(who.transform, Fx.Gold); Fx.Current.Ring(who.Position, Fx.Gold); break;
                case SkillUse.Stance: loop = Loop(skill.use, art.ward, 8f, true, Layers.Effects); break;
            }
            if (loop == null) return;
            loop.transform.position = at;
            loop.Restart();
        }

        private void LateUpdate()
        {
            Combatant hero = PlayerController.Body;
            if (hero == null) return;
            Ward(hero);
            Outline(hero);
            Marks();
        }

        /// <summary>O escudo de luz acompanha o heroi e some junto com a postura.</summary>
        private void Ward(Combatant hero)
        {
            if (!shows.TryGetValue(SkillUse.Stance, out SpriteLoop ward) || !ward.gameObject.activeSelf) return;
            if (hero.Dead || hero.Fighter.Effects.All(e => e.Guard <= 0f)) { ward.gameObject.SetActive(false); return; }
            ward.transform.position = hero.Position + Vector2.up * (hero.Height * 0.5f);
        }

        // ---------- Fibra de Aco e Foco do Cacador: contorno que pulsa (dourado ou verde) e rastro dos passos
        private const float GhostEvery = 0.07f, GhostTime = 0.32f;
        private static readonly Vector2[] Sides = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        private readonly SpriteRenderer[] edges = new SpriteRenderer[4], ghosts = new SpriteRenderer[6];
        private readonly float[] born = { -9f, -9f, -9f, -9f, -9f, -9f };
        private float nextGhost;
        private int ghost;

        private void Outline(Combatant hero)
        {
            bool on = !hero.Dead && hero.Fighter.Effects.Any(e => e.Ward > 0f || e.Haste > 0f);
            Color tint = hero.Fighter.Effects.Any(e => e.Ward > 0f) ? Fx.Gold : Fx.Green;
            if (edges[0] == null)
            {
                if (!on) return;
                for (int i = 0; i < edges.Length; i++) edges[i] = Silhouette.Child(hero.transform, "Contorno");
                for (int i = 0; i < ghosts.Length; i++) ghosts[i] = Silhouette.Child(null, "Rastro");
            }
            SpriteRenderer body = hero.GetComponent<SpriteRenderer>();
            float glow = 0.6f + 0.4f * Mathf.Sin(Time.time * 7f);
            for (int i = 0; i < edges.Length; i++)
            {
                edges[i].enabled = on;
                if (!on) continue;
                Silhouette.Copy(body, edges[i], new Color(tint.r, tint.g, tint.b, glow), -1);
                edges[i].transform.localPosition = Sides[i] * (2f / WorldView.PixelsPerUnit) + hero.Jolt.Offset;
            }
            if (on && hero.Mover.IsMoving && Time.time >= nextGhost)
            {
                nextGhost = Time.time + GhostEvery;
                ghost = (ghost + 1) % ghosts.Length;
                Silhouette.Copy(body, ghosts[ghost], Color.clear, -2);
                ghosts[ghost].transform.position = hero.Position;
                born[ghost] = Time.time;
            }
            for (int i = 0; i < ghosts.Length; i++)
            {
                float t = (Time.time - born[i]) / GhostTime;
                ghosts[i].enabled = t < 1f;
                if (t < 1f) ghosts[i].color = new Color(tint.r, tint.g, tint.b, 0.5f * (1f - t));
            }
        }

        // ---------- marcas sobre a cabeca: estrelas de quem ficou atordoado, escudo partido de quem aceitou a afronta
        private const float MarkFps = 8f;
        private readonly List<SpriteRenderer> heads = new List<SpriteRenderer>();

        private void Marks()
        {
            SkillArt art = SkillArt.Current;
            int used = 0, frame = (int)(Time.time * MarkFps);
            foreach (Combatant body in MonsterController.All.Select(m => m.Body).Append(PlayerController.Body))
            {
                if (body == null || body.Dead) continue;
                foreach (Effect e in body.Fighter.Effects)
                {
                    Sprite[] show = e.Stun ? art.stars : e.Sunder > 0f ? art.mark : null;
                    if (show == null) continue;
                    if (used == heads.Count)
                    {
                        SpriteRenderer r = new GameObject("Marca").AddComponent<SpriteRenderer>();
                        r.sharedMaterial = art.material;
                        r.sortingLayerName = Layers.Effects;
                        heads.Add(r);
                    }
                    SpriteRenderer head = heads[used++];
                    head.enabled = true;
                    head.sprite = show[frame % show.Length];
                    head.transform.position = body.Position + Vector2.up * (body.Height + (e.Stun ? 0.05f : 0.45f));
                }
            }
            for (int i = used; i < heads.Count; i++) heads[i].enabled = false;
        }
    }
}
