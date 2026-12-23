using System.Collections.Generic;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Habilidades dos monstros no mundo: a area marcada no chao, que enche ate a hora, e o efeito quando ela sai.</summary>
    public class MobEffects : MonoBehaviour
    {
        private const float BurstFps = 11f;

        private readonly Dictionary<string, SpriteRenderer> shows = new Dictionary<string, SpriteRenderer>();
        private readonly Dictionary<Combatant, SpriteRenderer> warnings = new Dictionary<Combatant, SpriteRenderer>();
        private readonly List<Combatant> done = new List<Combatant>();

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
            MobSkillArt art = SkillArt.Current.Mob(skill.id);
            Play(skill.id + " atras", art.back, Layers.LowPlants, at);
            Play(skill.id + " na frente", art.front, Layers.Effects, at);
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
            foreach (var w in warnings)
            {
                if (w.Key == null || w.Key.Channeling == null) { w.Value.gameObject.SetActive(false); done.Add(w.Key); continue; }
                Sprite[] frames = SkillArt.Current.Mob(w.Key.Channeling.id).warning;
                w.Value.sprite = frames[Mathf.Min(frames.Length - 1, (int)(w.Key.ChannelPart * frames.Length))];
            }
            foreach (Combatant c in done) warnings.Remove(c);
            done.Clear();
        }
    }
}
