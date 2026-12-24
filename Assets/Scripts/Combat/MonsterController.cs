using System.Collections.Generic;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Corpo do monstro: executa o que o MonsterMind decide, escolhe o alvo, chama o bando e recolhe itens.</summary>
    [RequireComponent(typeof(Combatant))]
    public class MonsterController : MonoBehaviour
    {
        private const float RepathTime = 0.35f, CorpseTime = 1.3f, FadeTime = 0.6f, Elbow = 1f, ShoveSpeed = 1.2f, Roam = 3.5f;
        private const float Grace = 1f, SeekEvery = 1f, SeekRadius = 6f, GrabDistance = 0.45f, ThreatFloor = 0.15f, Detour = 2f;
        private const int BagSize = 5;

        private static readonly List<MonsterController> all = new List<MonsterController>();
        public static IReadOnlyList<MonsterController> All => all;

        public Combatant Body { get; private set; }
        public MonsterData Data { get; private set; }
        public MonsterState State => mind.State;
        public Combatant Target => threat.Target;
        /// <summary>Itens que o saqueador carrega. Voltam ao chao quando ele cai.</summary>
        public IReadOnlyList<LootDrop> Bag => bag;

        private readonly List<LootDrop> bag = new List<LootDrop>();
        private MonsterMind mind;
        private Threat<Combatant> threat;
        private MobSkillBook book;
        private LootDrop prize;
        private Vector2 home;
        private float repath, seek, deadFor, born = -1f;
        private bool lost, strolling, enraged;
        private SpriteRenderer[] sprites;

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        /// <param name="fresh">Acabou de renascer: surge aos poucos e, por um instante, nao ataca nem e atacado.</param>
        public void Setup(MonsterData data, bool fresh = false)
        {
            Data = data;
            home = transform.position;
            mind = new MonsterMind(data.Traits, data.sight, data.leash, new Dice(Random.Range(1, int.MaxValue)));
            threat = new Threat<Combatant>(data.stats.maxHp * ThreatFloor);
            book = new MobSkillBook(data.skills, new Dice(Random.Range(1, int.MaxValue)));
            sprites = GetComponentsInChildren<SpriteRenderer>();
            Body = GetComponent<Combatant>();
            Body.Setup(data.name, data.height * CharacterAnimator.Scale, new Fighter(data.stats) { Boss = data.boss });
            Body.Seer = data.Has(MonsterTraits.Detector);
            Body.Rivals = reach => PlayerController.Body.Dead || Vector2.Distance(PlayerController.Body.Position, Body.Position) > reach ? System.Array.Empty<Combatant>() : new[] { PlayerController.Body };
            Body.Attacked += Wounded;
            Body.Taunted += by => { threat.Taunt(by); mind.Provoke(); };
            Body.Died += Fall;
            if (!fresh) return;
            Body.Shelter(Grace);
            born = Time.time;
            Fade(0f);
        }

        private void Update()
        {
            if (Body.Dead) { Vanish(); return; }
            if (born >= 0f)
            {
                float t = (Time.time - born) / Grace;
                Fade(Mathf.Clamp01(t));
                if (t < 1f) return;
                born = -1f;
            }
            book.Tick(Time.deltaTime);
            Flush();
            if (Body.Fighter.Stunned) return;
            if (Body.Channeling == null) SpreadOut();
            if (Body.IsActing) return;
            // quem ele observa: o alvo atual ou, sossegado, o jogador mais proximo (por enquanto existe um so)
            Combatant foe = threat.Target != null ? threat.Target : PlayerController.Body;
            Vector2 toFoe = foe.Position - Body.Position;
            MonsterState before = mind.State, now = mind.Decide(Time.deltaTime, new Senses { distance = toFoe.magnitude, range = Data.stats.range, fromHome = Vector2.Distance(Body.Position, home), alive = !foe.Dead, hidden = foe.Hidden, unreachable = lost });
            if (now == MonsterState.Chase || now == MonsterState.Attack) { threat.Notice(foe); prize = null; strolling = false; }
            if (now == MonsterState.Return && before != now) { if (lost) Body.Fighter.Restore(); threat.Forget(); lost = false; repath = 0f; }
            if (before == MonsterState.Return && mind.Calm) { Body.Fighter.Restore(); Body.Fighter.Cleanse(); book.Reset(); }
            repath -= Time.deltaTime;
            if (now == MonsterState.Chase || now == MonsterState.Attack)
            {
                MobSkill skill = book.Choose(Time.deltaTime, (float)Body.Fighter.Hp / Body.Fighter.Stats.maxHp, toFoe.magnitude);
                if (skill != null) { Body.Channel(skill, foe); return; }
            }
            switch (now)
            {
                case MonsterState.Idle:
                case MonsterState.Wander: if (!Scavenge()) Wander(); break;
                case MonsterState.Chase: if (repath <= 0f) Pursue(foe.Position - toFoe.normalized * (Data.stats.range * 0.8f)); break;
                case MonsterState.Attack:
                    lost = false;
                    if (Body.Mover.IsMoving) Body.Mover.Stop();
                    Body.TryStrike(foe);
                    break;
                case MonsterState.Return: if (repath <= 0f) Walk(home, Data.speed * 1.5f); break;
            }
        }

        /// <summary>Caminho inexistente, ou uma volta enorme por causa de rio e mata, conta como alvo inalcancavel.</summary>
        private void Pursue(Vector2 point)
        {
            Walk(point, Data.Pace(Vector2.Distance(point, Body.Position)));
            lost = !Body.Mover.IsMoving || Body.Mover.Remaining > Data.leash * Detour;
        }

        private void Wounded(Combatant by, int damage)
        {
            if (by != null) threat.Hurt(by, damage);
            mind.Provoke();
            if (by != null && !Body.Dead && Data.Has(MonsterTraits.Assist)) CallForHelp(by);
        }

        /// <summary>Vizinhos da mesma especie que estao sossegados vem ajudar. Quem atende nao chama outros, para nao puxar o mapa inteiro.</summary>
        private void CallForHelp(Combatant against)
        {
            foreach (MonsterController m in all)
            {
                if (m == this || m.Data.id != Data.id || m.Body.Dead || m.Body.Sheltered || Vector2.Distance(m.Body.Position, Body.Position) > Data.help || !m.mind.Answer()) continue;
                m.threat.Notice(against);
                Hud.Current.Float(m.Body.Position + Vector2.up * (m.Body.Height + 0.2f), "!", new Color32(255, 160, 130, 255), 18f);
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

        /// <summary>Saqueador: vai ate um item esquecido perto dele e guarda. Devolve verdadeiro enquanto esta ocupado com isso.</summary>
        private bool Scavenge()
        {
            if (!Data.Has(MonsterTraits.Looter) || bag.Count >= BagSize) return false;
            if (prize != null && !prize.isActiveAndEnabled) { prize = null; Body.Mover.Stop(); }
            if (prize == null)
            {
                if ((seek -= Time.deltaTime) > 0f) return false;
                seek = SeekEvery;
                foreach (LootDrop l in LootDrop.All)
                    if (l.Forgotten && Vector2.Distance(l.Position, home) < Data.leash && Vector2.Distance(l.Position, Body.Position) < (prize == null ? SeekRadius : Vector2.Distance(prize.Position, Body.Position))) prize = l;
                if (prize == null) return false;
                Walk(prize.Position, Data.speed);
            }
            if (Vector2.Distance(prize.Position, Body.Position) <= GrabDistance)
            {
                Body.Mover.Stop();
                bag.Add(prize);
                prize.Stow();
                Hud.Current.Float(Body.Position + Vector2.up * (Body.Height + 0.2f), "guardou " + prize.Item.name, new Color32(205, 214, 226, 255), 11f);
                prize = null;
            }
            else if (!Body.Mover.IsMoving) prize = null; // nao ha caminho ate la
            return prize != null;
        }

        private void Wander()
        {
            if (mind.State != MonsterState.Wander) return;
            if (strolling) { if (!Body.Mover.IsMoving) { strolling = false; mind.Rest(); } return; }
            Vector2 point = home + Vector2.Scale(Random.insideUnitCircle, new Vector2(1f, 0.7f)) * Roam;
            if (WorldMap.Current.IsBlocked(point)) { mind.Rest(); return; }
            Walk(point, Data.speed * 0.6f);
            strolling = true;
        }

        private void Fall()
        {
            mind.Die();
            for (int i = 0; i < bag.Count; i++) bag[i].Release(Body.Position, i);
            bag.Clear();
            if (Body.LastAttacker == null || Body.LastAttacker != PlayerController.Body) return;
            Reward reward = Progress.Defeat(Data.id);
            LootDrop.Scatter(reward.drops, Body.Position);
            if (reward.exp > 0) Hud.Current.Float(Body.Position + Vector2.up * (Body.Height + 0.35f), "+" + reward.exp + " exp", new Color32(255, 227, 154, 255), 12f);
            if (Data.boss) Progress.Notices.Enqueue($"Você derrotou o {Data.name}, chefe dos {WorldMap.Current.Data.name}!");
        }

        /// <summary>Enfurecido ou provocado, o corpo fica avermelhado.</summary>
        private void Flush()
        {
            bool now = false;
            foreach (Effect e in Body.Fighter.Effects) now |= e.Haste > 0f || e.Rage > 0f;
            if (now == enraged) return;
            enraged = now;
            SpriteRenderer body = GetComponent<SpriteRenderer>();
            Color c = now ? new Color(1f, 0.72f, 0.66f) : Color.white;
            c.a = body.color.a;
            body.color = c;
        }

        private void Fade(float alpha) { foreach (SpriteRenderer s in sprites) { Color c = s.color; c.a = alpha; s.color = c; } }

        private void Vanish()
        {
            deadFor += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01((deadFor - CorpseTime) / FadeTime);
            Fade(alpha);
            if (alpha <= 0f) Destroy(gameObject);
        }

        /// <summary>Monstro vivo sob o cursor; em sobreposicao vence o que esta na frente.</summary>
        public static MonsterController At(Vector2 p)
        {
            MonsterController best = null;
            foreach (MonsterController m in all)
            {
                Vector2 d = p - m.Body.Position;
                if (!m.Body.Dead && !m.Body.Sheltered && Mathf.Abs(d.x) < 0.65f * CharacterAnimator.Scale && d.y > -0.25f * CharacterAnimator.Scale && d.y < m.Body.Height && (best == null || m.Body.Position.y < best.Body.Position.y)) best = m;
            }
            return best;
        }

        private void OnDrawGizmosSelected()
        {
            if (Data == null) return;
            Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, Data.sight);
            Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(home, Data.leash);
            Gizmos.color = Color.magenta; Gizmos.DrawWireSphere(transform.position, Data.help);
        }
    }
}
