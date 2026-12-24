using System;
using System.Collections.Generic;
using System.Linq;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Corpo de um combatente: aplica as regras no momento do impacto e toca as animacoes.</summary>
    [RequireComponent(typeof(PathMover))]
    public class Combatant : MonoBehaviour
    {
        private const float Elbow = 1.1f, Windup = 0.25f, StrikeTime = 0.5f, CastTime = 0.62f, Reach = 1.35f, Recover = 0.35f, StumbleTime = 0.35f; // o impacto cai no 4o quadro do ataque

        /// <summary>Alguem foi golpeado (acerto ou erro). A interface e os efeitos escutam aqui.</summary>
        public static event Action<Combatant, HitResult> AnyStruck;
        /// <summary>Uma habilidade fez efeito: quem usou, qual e o alvo (nulo se nao tem).</summary>
        public static event Action<Combatant, SkillDef, Combatant> AnyCast;
        /// <summary>Um monstro comecou a preparar uma habilidade, ou ela acabou de sair: quem, qual e o centro no chao.</summary>
        public static event Action<Combatant, MobSkill, Vector2> AnyChannel, AnyBlast;
        /// <summary>O veneno tirou vida de alguem, ou um pulso devolveu.</summary>
        public static event Action<Combatant, int> AnyBled, AnyPulsed;
        /// <summary>Dados usados no combate. Testes trocam por valores fixos.</summary>
        public static IDice Dice { get; set; } = new Dice(Environment.TickCount);

        /// <summary>Levou um ataque: de quem e quanto doeu (0 = errou).</summary>
        public event Action<Combatant, int> Attacked;
        /// <summary>Alguem chamou a atencao dele com um brado.</summary>
        public event Action<Combatant> Taunted;
        public event Action Died;

        public string DisplayName { get; private set; }
        public float Height { get; private set; }
        public Combatant LastAttacker { get; private set; }
        public Fighter Fighter { get; private set; }
        public PathMover Mover { get; private set; }
        public Vector2 Position => transform.position;
        public bool Dead => Fighter.Dead;
        /// <summary>No meio de um golpe: nao anda.</summary>
        public bool IsActing => Time.time < actingUntil;
        /// <summary>Acabou de surgir: nao da nem leva golpes.</summary>
        public bool Sheltered => Time.time < shelteredUntil;
        /// <summary>Passa por caido: so os detectores percebem.</summary>
        public bool Hidden => Fighter.Hidden;
        /// <summary>Nao se deixa enganar por quem finge.</summary>
        public bool Seer { get; set; }
        /// <summary>Tranco, clarao e pausa dos golpes, so na aparencia.</summary>
        public BodyJolt Jolt { get; private set; }

        /// <summary>Inimigos vivos a uma distancia. Quem controla o personagem define.</summary>
        public Func<float, IEnumerable<Combatant>> Rivals { get; set; }

        /// <summary>Paga as flechas de um tiro; falso = nao havia. Nulo = nao gasta nada. Quem controla o personagem define.</summary>
        public Func<int, bool> Quiver { get; set; }
        /// <summary>Terminou um trabalho manual, como entalhar flechas.</summary>
        public event Action<SkillDef> Crafted;
        /// <summary>Lugar do chao escolhido para a ultima habilidade de area.</summary>
        public Vector2 Spot { get; private set; }

        /// <summary>Habilidade em preparo e quanto dela ja passou, de 0 a 1.</summary>
        public MobSkill Channeling { get; private set; }
        /// <summary>Para onde vai a magia em preparo. Travada no comeco: da para sair da frente.</summary>
        public Vector2 Bearing { get; private set; }
        /// <summary>Chama outros monstros para a luta. Quem controla o personagem define.</summary>
        public Action<MobSkill> Summons { get; set; }
        public float ChannelPart => Channeling == null ? 0f : Mathf.Clamp01(1f - (impactAt - Time.time) / Channeling.cast);
        private bool swung;

        private Action impact; // o que acontece no momento do impacto
        private float impactAt, actingUntil, shelteredUntil, spinFrom = -1f;
        private Vector2 facing;

        public void Setup(string displayName, float height, Fighter fighter) { DisplayName = displayName; Height = height; Fighter = fighter; Mover = GetComponent<PathMover>(); fighter.Bled += lost => AnyBled?.Invoke(this, lost); fighter.Pulsed += won => AnyPulsed?.Invoke(this, won); Jolt = gameObject.AddComponent<BodyJolt>(); }

        public void Shelter(float seconds) => shelteredUntil = Time.time + seconds;

        public bool TryStrike(Combatant target)
        {
            if (IsActing || Sheltered || target.Dead || target.Sheltered || !Fighter.TryBegin()) return false;
            if (Fighter.Stats.Ranged) Act(CharacterAction.Attack, target.Position - Position, StrikeTime, () => Shoot(target, null, null));
            else Act(CharacterAction.Attack, target.Position - Position, StrikeTime, () => Hit(target, null, null), true);
            return true;
        }

        /// <summary>O alvo esta ao alcance e, para quem luta de longe, nada tapa a linha de tiro.</summary>
        public bool Reaches(Combatant target, float slack = 1f)
        {
            Vector2 d = target.Position - Position;
            float range = Fighter.Stats.range;
            return Fighter.Stats.Ranged ? Ground.Tiles(d.x, d.y) <= range + (slack - 1f) && WorldMap.Current.Sees(Position, target.Position) : d.magnitude <= range * slack;
        }

        /// <summary>Usa uma habilidade em um lugar do chao.</summary>
        public bool TryCast(SkillDef skill, SkillRank rank, Vector2 spot)
        {
            if (IsActing || !Fighter.TryCast(skill, rank)) return false;
            Spot = spot;
            Act(CharacterAction.Skill, spot - Position, CastTime, () => Land(skill, rank, null));
            if (skill.cast > 0f) { impactAt = Time.time + skill.cast; actingUntil = Mathf.Max(actingUntil, impactAt + 0.1f); }
            return true;
        }

        /// <summary>Usa uma habilidade. target so vale para golpes; os demais alcancam quem estiver em volta no impacto.</summary>
        public bool TryCast(SkillDef skill, SkillRank rank, Combatant target)
        {
            if (IsActing || (skill.use == SkillUse.Strike || skill.use == SkillUse.Shot) && (target == null || target.Dead || target.Sheltered) || !Fighter.TryCast(skill, rank)) return false;
            if (skill.use == SkillUse.Feign) { Mover.Stop(); Land(skill, rank, target); return true; } // cai na hora
            Act(skill.Offensive ? CharacterAction.Attack : CharacterAction.Skill, target != null ? target.Position - Position : Vector2.zero, CastTime, () => Land(skill, rank, target), skill.use == SkillUse.Strike);
            if (skill.use == SkillUse.Spin) spinFrom = Time.time;
            return true;
        }

        /// <summary>Prepara uma habilidade de monstro: fica parado ate ela sair. O lugar e escolhido agora, entao da para sair dele.</summary>
        public void Channel(MobSkill skill, Combatant target)
        {
            Vector2 spot = skill.Aimed ? target.Position : Position;
            Mover.Stop();
            Mover.Animator.Face(target.Position - Position);
            Channeling = skill;
            Bearing = target.Position - Position;
            swung = false;
            impactAt = Time.time + skill.cast;
            actingUntil = impactAt + Recover;
            impact = () => Release(skill, spot);
            AnyChannel?.Invoke(this, skill, spot);
        }

        private void Release(MobSkill skill, Vector2 spot)
        {
            Channeling = null;
            AnyBlast?.Invoke(this, skill, spot);
            if (skill.haste > 0f || skill.harden > 0f) Fighter.Apply(new Effect(skill));
            if (!string.IsNullOrEmpty(skill.summon)) Summons?.Invoke(skill);
            if (!skill.Area) return;
            foreach (Combatant c in Rivals(float.MaxValue).ToArray())
            {
                Vector2 d = c.Position - spot;
                if (!skill.Catches(d.x, d.y, Bearing.x, Bearing.y)) continue;
                HitResult hit = Fighter.Afflict(c.Fighter, Dice, skill);
                if (hit.Landed) c.Receive(this, hit);
                if (skill.pull > 0f && !c.Dead) c.Shove(-d, Mathf.Min(skill.pull, d.magnitude - Elbow));
            }
        }

        private void Act(CharacterAction action, Vector2 toward, float seconds, Action onImpact, bool lunge = false)
        {
            Mover.Stop();
            Mover.Animator.Face(toward);
            Mover.Animator.Play(action);
            facing = toward.sqrMagnitude > 0f ? toward : Vector2.down;
            impact = onImpact;
            impactAt = Time.time + Windup;
            actingUntil = Time.time + seconds;
            if (lunge) Jolt.Lunge(toward, Windup);
        }

        private void Land(SkillDef skill, SkillRank rank, Combatant target)
        {
            if ((skill.use == SkillUse.Strike || skill.use == SkillUse.Dare || skill.use == SkillUse.Shot) && (target == null || target.Dead)) return; // caiu antes do impacto
            if (skill.use == SkillUse.Shot) { Shoot(target, skill, rank); return; }
            if (skill.use == SkillUse.Rain && Quiver != null && !Quiver(rank.arrows)) return;
            AnyCast?.Invoke(this, skill, target);
            switch (skill.use)
            {
                case SkillUse.Strike: Hit(target, skill, rank); break;
                case SkillUse.Spin: foreach (Combatant c in Rivals(skill.radius).ToArray()) c.Receive(this, Fighter.Strike(c.Fighter, Dice, skill, rank)); break;
                case SkillUse.Stance: Fighter.Apply(new Effect(skill.id, rank)); break;
                case SkillUse.Shout: foreach (Combatant c in Rivals(skill.radius).ToArray()) { c.Fighter.Apply(new Effect(skill.id, rank)); c.Taunted?.Invoke(this); } break;
                case SkillUse.Dare: if (target.Fighter.Boss) target.Fighter.Soften(); else target.Fighter.Apply(new Effect(skill.id, rank)); target.Taunted?.Invoke(this); break; // o chefe so perde a couraca e vem para cima
                case SkillUse.Rain: Rain(skill, rank); break;
                case SkillUse.Craft: Crafted?.Invoke(skill); break;
                case SkillUse.Mend: AnyPulsed?.Invoke(this, Fighter.Mend(rank.heal)); break;
                case SkillUse.Feign: Fighter.Apply(new Effect(skill.id, rank.seconds, true)); break;
            }
        }

        private const float ArrowGap = 0.08f, Recoil = 0.15f, RainTime = 0.24f, RainFall = 0.22f;
        private const int RainArrows = 7;

        /// <summary>Solta a flecha. O resultado e decidido agora; o alvo so sente quando ela chega.</summary>
        private void Shoot(Combatant target, SkillDef skill, SkillRank rank)
        {
            if (target == null || target.Dead || target.Hidden && !Seer || !Reaches(target, Reach)) return; // o alvo escapou: a flecha volta para a aljava
            if (Quiver != null && !Quiver(rank?.arrows ?? 1)) return;
            if (skill != null) { AnyCast?.Invoke(this, skill, target); Jolt.Lunge(Position - target.Position, BodyJolt.LungeTime * 0.4f, Recoil); }
            Vector2 from = Position + Vector2.up * (Height * 0.5f);
            for (int i = 0; i < (rank?.shots ?? 1); i++)
            {
                HitResult hit = Fighter.Aim(target.Fighter, Dice, rank?.power ?? 1f, rank?.aim ?? 0f);
                Arrows.Current.Fly(from, () => target == null ? from : target.Position + Vector2.up * (target.Height * 0.5f), () =>
                {
                    if (target != null && !target.Dead) target.Receive(this, target.Fighter.Take(hit));
                }, i * ArrowGap, skill == null ? (Color?)null : Fx.Gold);
            }
        }

        /// <summary>Chuva de flechas: atinge quem estiver no quadrado quando elas caem e empurra para fora.</summary>
        private void Rain(SkillDef skill, SkillRank rank)
        {
            Vector2 spot = Spot;
            for (int i = 0; i < RainArrows; i++)
            {
                Vector2 at = i == 0 ? spot : spot + new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * (skill.radius * (0.35f + 0.1f * i));
                Arrows.Current.Drop(at, RainTime * i / RainArrows, i > 0 ? (Action)null : () =>
                {
                    WorldView.Current.Shake(2f, 0.16f);
                    Fx.Current.Ring(spot, Fx.Gold);
                    foreach (Combatant c in Rivals(float.MaxValue).ToArray())
                    {
                        Vector2 d = c.Position - spot;
                        if (Ground.Tiles(d.x, d.y) > skill.radius) continue;
                        c.Receive(this, Fighter.Strike(c.Fighter, Dice, skill, rank));
                        if (!c.Dead && !c.Fighter.Boss) c.Shove(d.sqrMagnitude > 0.01f ? d : c.Position - Position, rank.push);
                    }
                });
            }
        }

        private Vector2 shove; // empurrao que falta deslizar
        private const float ShoveSpeed = 9f;

        /// <summary>Desliza alguns tiles e para no primeiro obstaculo.</summary>
        public void Shove(Vector2 direction, float tiles) { if (tiles > 0f) { Mover.Stop(); shove = direction.normalized * tiles; } }

        private void Slide()
        {
            Vector2 step = Vector2.ClampMagnitude(shove, ShoveSpeed * Time.deltaTime);
            if (WorldMap.Current.IsBlocked(Position + step)) { shove = Vector2.zero; return; }
            transform.position = Position + step;
            shove -= step;
        }

        private void Hit(Combatant target, SkillDef skill, SkillRank rank)
        {
            if (target != null && target.Hidden && !Seer) return; // para ele, ja caiu
            if (target == null || target.Dead || Vector2.Distance(Position, target.Position) > Fighter.Stats.range * Reach) return; // o alvo escapou
            target.Receive(this, skill == null ? Fighter.Strike(target.Fighter, Dice) : Fighter.Strike(target.Fighter, Dice, skill, rank));
        }

        private void Update()
        {
            Fighter.Walking = Mover.IsMoving;
            Fighter.Tick(Time.deltaTime);
            if (shove != Vector2.zero) Slide();
            if (Fighter.Stunned) { impact = null; if (Mover.IsMoving) Mover.Stop(); }
            if (spinFrom >= 0f) Whirl();
            if (Channeling != null && !swung && Time.time >= impactAt - Windup) { swung = true; Mover.Animator.Play(CharacterAction.Attack); }
            if (impact == null || Time.time < impactAt) return;
            Action now = impact;
            impact = null;
            if (!Dead) now();
        }

        /// <summary>Uma volta completa do corpo durante o Giro.</summary>
        private void Whirl()
        {
            float t = (Time.time - spinFrom) / StrikeTime;
            if (t >= 1f || Dead) { spinFrom = -1f; t = 0f; }
            Mover.Animator.Face(Quaternion.Euler(0f, 0f, -360f * t) * facing);
        }

        public void Receive(Combatant attacker, HitResult hit)
        {
            if (Sheltered) return;
            LastAttacker = attacker;
            if (hit.Landed) { Jolt.Struck(hit.Critical); if (attacker != null && !attacker.Fighter.Stats.Ranged) attacker.Jolt.Pause(hit.Critical); }
            AnyStruck?.Invoke(this, hit);
            Attacked?.Invoke(attacker, hit.Damage);
            if (hit.Killed)
            {
                impact = null;
                Channeling = null;
                Mover.Stop();
                Mover.Animator.Die();
                Died?.Invoke();
            }
            else if (hit.Landed && Mover.IsMoving) { if (!Fighter.Steady) Mover.Stumble(StumbleTime); }
            else if (hit.Landed && !IsActing) Mover.Animator.Play(CharacterAction.Hit);
        }
    }
}
