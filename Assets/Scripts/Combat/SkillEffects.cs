using System.Collections.Generic;
using System.Linq;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Mostra as habilidades no mundo: rastro do Talho, vento do Giro, escudo da Guarda e ondas do Brado.</summary>
    public class SkillEffects : MonoBehaviour
    {
        private readonly Dictionary<string, SpriteLoop> shows = new Dictionary<string, SpriteLoop>();

        private void OnEnable() => Combatant.AnyCast += Show;
        private void OnDisable() => Combatant.AnyCast -= Show;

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
            switch (skill.use)
            {
                case SkillUse.Strike:
                    loop = Loop(skill.use, art.slash, 18f, false, Layers.Effects);
                    at = target.Position + Vector2.up * (target.Height * 0.5f);
                    loop.GetComponent<SpriteRenderer>().flipX = target.Position.x < who.Position.x;
                    break;
                case SkillUse.Spin: loop = Loop(skill.use, art.spin, 16f, false, Layers.Effects); break;
                case SkillUse.Shout: loop = Loop(skill.use, art.shout, 14f, false, Layers.LowPlants); loop.GetComponent<SpriteRenderer>().sortingOrder = 5; break;
                case SkillUse.Stance: loop = Loop(skill.use, art.ward, 8f, true, Layers.Effects); break;
            }
            if (loop == null) return;
            loop.transform.position = at;
            loop.Restart();
        }

        /// <summary>O escudo de luz acompanha o heroi e some junto com a postura.</summary>
        private void LateUpdate()
        {
            if (!shows.TryGetValue(SkillUse.Stance, out SpriteLoop ward) || !ward.gameObject.activeSelf) return;
            Combatant hero = PlayerController.Body;
            if (hero == null || hero.Dead || hero.Fighter.Effects.All(e => e.Guard <= 0f)) { ward.gameObject.SetActive(false); return; }
            ward.transform.position = hero.Position + Vector2.up * (hero.Height * 0.5f);
        }
    }
}
