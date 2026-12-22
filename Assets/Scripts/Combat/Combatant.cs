using System;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Corpo de um combatente: aplica as regras no momento do impacto e toca as animacoes.</summary>
    [RequireComponent(typeof(PathMover))]
    public class Combatant : MonoBehaviour
    {
        private const float Windup = 0.25f, StrikeTime = 0.5f, Reach = 1.35f; // o impacto cai no 4o quadro do ataque

        /// <summary>Alguem foi golpeado (acerto ou erro). A interface e os efeitos escutam aqui.</summary>
        public static event Action<Combatant, HitResult> AnyStruck;
        /// <summary>Dados usados no combate. Testes trocam por valores fixos.</summary>
        public static IDice Dice { get; set; } = new Dice(Environment.TickCount);

        public event Action<Combatant> Attacked;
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

        private Combatant victim;
        private float impactAt, actingUntil;

        public void Setup(string displayName, float height, Fighter fighter) { DisplayName = displayName; Height = height; Fighter = fighter; Mover = GetComponent<PathMover>(); }

        public bool TryStrike(Combatant target)
        {
            if (IsActing || target.Dead || !Fighter.TryBegin()) return false;
            Mover.Stop();
            Mover.Animator.Face(target.Position - Position);
            Mover.Animator.Play(CharacterAction.Attack);
            victim = target;
            impactAt = Time.time + Windup;
            actingUntil = Time.time + StrikeTime;
            return true;
        }

        private void Update()
        {
            Fighter.Tick(Time.deltaTime);
            if (victim == null || Time.time < impactAt) return;
            Combatant target = victim;
            victim = null;
            if (Dead || target.Dead || Vector2.Distance(Position, target.Position) > Fighter.Stats.range * Reach) return; // o alvo escapou
            target.Receive(this, Fighter.Strike(target.Fighter, Dice));
        }

        public void Receive(Combatant attacker, HitResult hit)
        {
            LastAttacker = attacker;
            AnyStruck?.Invoke(this, hit);
            Attacked?.Invoke(attacker);
            if (hit.Killed)
            {
                victim = null;
                Mover.Stop();
                Mover.Animator.Die();
                Died?.Invoke();
            }
            else if (hit.Landed && !IsActing && !Mover.IsMoving) Mover.Animator.Play(CharacterAction.Hit);
        }
    }
}
