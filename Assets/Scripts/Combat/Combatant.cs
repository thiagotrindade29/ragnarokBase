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
        private const float Windup = 0.25f, StrikeTime = 0.5f, CastTime = 0.62f, Reach = 1.35f; // o impacto cai no 4o quadro do ataque

        /// <summary>Alguem foi golpeado (acerto ou erro). A interface e os efeitos escutam aqui.</summary>
        public static event Action<Combatant, HitResult> AnyStruck;
        /// <summary>Uma habilidade fez efeito: quem usou, qual e o alvo (nulo se nao tem).</summary>
        public static event Action<Combatant, SkillDef, Combatant> AnyCast;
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
        /// <summary>Escondido: so os detectores enxergam. Nenhuma habilidade usa isto ainda.</summary>
        public bool Hidden { get; set; }

        /// <summary>Inimigos vivos a uma distancia. Quem controla o personagem define.</summary>
        public Func<float, IEnumerable<Combatant>> Rivals { get; set; }

        private Action impact; // o que acontece no momento do impacto
        private float impactAt, actingUntil, shelteredUntil, spinFrom = -1f;
        private Vector2 facing;

        public void Setup(string displayName, float height, Fighter fighter) { DisplayName = displayName; Height = height; Fighter = fighter; Mover = GetComponent<PathMover>(); }

        public void Shelter(float seconds) => shelteredUntil = Time.time + seconds;

        public bool TryStrike(Combatant target)
        {
            if (IsActing || Sheltered || target.Dead || target.Sheltered || !Fighter.TryBegin()) return false;
            Act(CharacterAction.Attack, target.Position - Position, StrikeTime, () => Hit(target, 1f));
            return true;
        }

        /// <summary>Usa uma habilidade. target so vale para golpes; os demais alcancam quem estiver em volta no impacto.</summary>
        public bool TryCast(SkillDef skill, SkillRank rank, Combatant target)
        {
            if (IsActing || skill.use == SkillUse.Strike && (target == null || target.Dead || target.Sheltered) || !Fighter.TryCast(skill, rank)) return false;
            Act(skill.Offensive ? CharacterAction.Attack : CharacterAction.Skill, target != null ? target.Position - Position : Vector2.zero, CastTime, () => Land(skill, rank, target));
            if (skill.use == SkillUse.Spin) spinFrom = Time.time;
            return true;
        }

        private void Act(CharacterAction action, Vector2 toward, float seconds, Action onImpact)
        {
            Mover.Stop();
            Mover.Animator.Face(toward);
            Mover.Animator.Play(action);
            facing = toward.sqrMagnitude > 0f ? toward : Vector2.down;
            impact = onImpact;
            impactAt = Time.time + Windup;
            actingUntil = Time.time + seconds;
        }

        private void Land(SkillDef skill, SkillRank rank, Combatant target)
        {
            if (skill.use == SkillUse.Strike && (target == null || target.Dead)) return; // caiu antes do impacto
            AnyCast?.Invoke(this, skill, target);
            switch (skill.use)
            {
                case SkillUse.Strike: Hit(target, rank.power); break;
                case SkillUse.Spin: foreach (Combatant c in Rivals(skill.radius).ToArray()) c.Receive(this, Fighter.Strike(c.Fighter, Dice, rank.power)); break;
                case SkillUse.Stance: Fighter.Apply(new Effect(skill.id, rank)); break;
                case SkillUse.Shout: foreach (Combatant c in Rivals(skill.radius).ToArray()) { c.Fighter.Apply(new Effect(skill.id, rank)); c.Taunted?.Invoke(this); } break;
            }
        }

        private void Hit(Combatant target, float power)
        {
            if (target == null || target.Dead || Vector2.Distance(Position, target.Position) > Fighter.Stats.range * Reach) return; // o alvo escapou
            target.Receive(this, Fighter.Strike(target.Fighter, Dice, power));
        }

        private void Update()
        {
            Fighter.Tick(Time.deltaTime);
            if (spinFrom >= 0f) Whirl();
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
            AnyStruck?.Invoke(this, hit);
            Attacked?.Invoke(attacker, hit.Damage);
            if (hit.Killed)
            {
                impact = null;
                Mover.Stop();
                Mover.Animator.Die();
                Died?.Invoke();
            }
            else if (hit.Landed && !IsActing && !Mover.IsMoving) Mover.Animator.Play(CharacterAction.Hit);
        }
    }
}
