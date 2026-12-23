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
        private const float Windup = 0.25f, StrikeTime = 0.5f, CastTime = 0.62f, Reach = 1.35f, Recover = 0.35f, StumbleTime = 0.35f; // o impacto cai no 4o quadro do ataque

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

        /// <summary>Habilidade em preparo e quanto dela ja passou, de 0 a 1.</summary>
        public MobSkill Channeling { get; private set; }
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
            Act(CharacterAction.Attack, target.Position - Position, StrikeTime, () => Hit(target, null, null), true);
            return true;
        }

        /// <summary>Usa uma habilidade. target so vale para golpes; os demais alcancam quem estiver em volta no impacto.</summary>
        public bool TryCast(SkillDef skill, SkillRank rank, Combatant target)
        {
            if (IsActing || skill.use == SkillUse.Strike && (target == null || target.Dead || target.Sheltered) || !Fighter.TryCast(skill, rank)) return false;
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
            if (skill.haste > 0f) Fighter.Apply(new Effect(skill));
            if (!skill.Area) return;
            foreach (Combatant c in Rivals(float.MaxValue).ToArray())
            {
                Vector2 d = c.Position - spot;
                if (!Ground.Inside(d.x, d.y, skill.radius)) continue;
                if (skill.power > 0f) c.Receive(this, Fighter.Blast(c.Fighter, Dice, skill.power));
                if (skill.poison > 0f) c.Fighter.Apply(new Effect(skill));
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
            if ((skill.use == SkillUse.Strike || skill.use == SkillUse.Dare) && (target == null || target.Dead)) return; // caiu antes do impacto
            AnyCast?.Invoke(this, skill, target);
            switch (skill.use)
            {
                case SkillUse.Strike: Hit(target, skill, rank); break;
                case SkillUse.Spin: foreach (Combatant c in Rivals(skill.radius).ToArray()) c.Receive(this, Fighter.Strike(c.Fighter, Dice, skill, rank)); break;
                case SkillUse.Stance: Fighter.Apply(new Effect(skill.id, rank)); break;
                case SkillUse.Shout: foreach (Combatant c in Rivals(skill.radius).ToArray()) { c.Fighter.Apply(new Effect(skill.id, rank)); c.Taunted?.Invoke(this); } break;
                case SkillUse.Dare: if (!target.Fighter.Boss) target.Fighter.Apply(new Effect(skill.id, rank)); target.Taunted?.Invoke(this); break; // o chefe so vem para cima
                case SkillUse.Mend: AnyPulsed?.Invoke(this, Fighter.Mend(rank.heal)); break;
                case SkillUse.Feign: Fighter.Apply(new Effect(skill.id, rank.seconds, true)); break;
            }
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
            if (hit.Landed) { Jolt.Struck(hit.Critical); attacker?.Jolt.Pause(hit.Critical); }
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
