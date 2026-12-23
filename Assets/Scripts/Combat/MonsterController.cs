using System.Collections.Generic;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Monstro do campo: passeia, persegue, ataca e volta para casa conforme o MonsterMind.</summary>
    [RequireComponent(typeof(Combatant))]
    public class MonsterController : MonoBehaviour
    {
        private const float RepathTime = 0.35f, CorpseTime = 1.3f, FadeTime = 0.6f, Elbow = 1f, ShoveSpeed = 1.2f;

        private static readonly List<MonsterController> all = new List<MonsterController>();
        public static IReadOnlyList<MonsterController> All => all;

        public Combatant Body { get; private set; }
        public MonsterData Data { get; private set; }

        private MonsterMind mind;
        private Vector2 home;
        private float rest, repath, deadFor;
        private bool goingHome;
        private SpriteRenderer[] sprites;

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        public void Setup(MonsterData data)
        {
            Data = data;
            home = transform.position;
            rest = Random.Range(0.5f, 4f);
            mind = new MonsterMind(data.aggressive, data.sight, data.leash);
            sprites = GetComponentsInChildren<SpriteRenderer>();
            Body = GetComponent<Combatant>();
            Body.Setup(data.name, data.height * CharacterAnimator.Scale, new Fighter(data.stats));
            Body.Attacked += _ => mind.Provoke();
            Body.Died += Reward;
        }

        private void Update()
        {
            if (Body.Dead) { Vanish(); return; }
            SpreadOut();
            if (Body.IsActing) return;
            Combatant hero = PlayerController.Body;
            Vector2 toHero = hero.Position - Body.Position;
            MonsterOrder order = mind.Decide(toHero.magnitude, !hero.Dead, Data.stats.range, Vector2.Distance(Body.Position, home));
            if (goingHome && order != MonsterOrder.Return) { goingHome = false; if (order == MonsterOrder.Idle) Body.Fighter.Restore(); }
            repath -= Time.deltaTime;
            switch (order)
            {
                case MonsterOrder.Idle: Wander(); break;
                case MonsterOrder.Chase:
                    if (repath <= 0f) Walk(hero.Position - toHero.normalized * (Data.stats.range * 0.8f), Data.speed);
                    break;
                case MonsterOrder.Strike:
                    if (Body.Mover.IsMoving) Body.Mover.Stop();
                    Body.TryStrike(hero);
                    break;
                case MonsterOrder.Return:
                    goingHome = true;
                    if (repath <= 0f) Walk(home, Data.speed * 1.5f);
                    break;
            }
        }

        private void Walk(Vector2 point, float speed) { repath = RepathTime; Body.Mover.Speed = speed; Body.Mover.MoveTo(point); }

        /// <summary>Monstros vizinhos se afastam, para nao lutarem empilhados no mesmo ponto.</summary>
        private void SpreadOut()
        {
            Vector2 push = Vector2.zero;
            foreach (MonsterController other in all)
            {
                Vector2 d = Body.Position - other.Body.Position;
                if (other == this || other.Body.Dead || d.sqrMagnitude >= Elbow * Elbow) continue;
                push += d.sqrMagnitude > 1e-4f ? d.normalized : all.IndexOf(this) < all.IndexOf(other) ? Vector2.left : Vector2.right;
            }
            if (push == Vector2.zero) return;
            Vector2 next = Body.Position + push.normalized * (ShoveSpeed * Time.deltaTime);
            if (!WorldMap.Current.IsBlocked(next)) transform.position = next;
        }

        private void Wander()
        {
            if (Body.Mover.IsMoving || (rest -= Time.deltaTime) > 0f) return;
            rest = Random.Range(1.5f, 6f);
            Vector2 point = home + Vector2.Scale(Random.insideUnitCircle, new Vector2(1f, 0.7f)) * 2.5f;
            if (!WorldMap.Current.IsBlocked(point)) Walk(point, Data.speed * 0.6f);
        }

        private void Reward()
        {
            if (Body.LastAttacker == null || Body.LastAttacker != PlayerController.Body) return;
            Reward reward = Progress.Defeat(Data.id);
            LootDrop.Scatter(reward.drops, Body.Position);
            if (reward.exp > 0) Hud.Current.Float(Body.Position + Vector2.up * (Body.Height + 0.35f), "+" + reward.exp + " exp", new Color32(255, 227, 154, 255), 12f);
        }

        private void Vanish()
        {
            deadFor += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01((deadFor - CorpseTime) / FadeTime);
            foreach (SpriteRenderer s in sprites) { Color c = s.color; c.a = alpha; s.color = c; }
            if (alpha <= 0f) Destroy(gameObject);
        }

        /// <summary>Monstro vivo sob o cursor; em sobreposicao vence o que esta na frente.</summary>
        public static MonsterController At(Vector2 p)
        {
            MonsterController best = null;
            foreach (MonsterController m in all)
            {
                Vector2 d = p - m.Body.Position;
                if (!m.Body.Dead && Mathf.Abs(d.x) < 0.65f * CharacterAnimator.Scale && d.y > -0.25f * CharacterAnimator.Scale && d.y < m.Body.Height && (best == null || m.Body.Position.y < best.Body.Position.y)) best = m;
            }
            return best;
        }
    }
}
