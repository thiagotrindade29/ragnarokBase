using System;

namespace Solverde.Rules
{
    /// <summary>Comportamentos que se combinam. None = so luta depois de levar um golpe.</summary>
    [Flags]
    public enum MonsterTraits
    {
        None = 0,
        /// <summary>Procura jogadores dentro da visao e ataca.</summary>
        Aggressive = 1,
        /// <summary>Ao levar um golpe, chama os vizinhos da mesma especie.</summary>
        Assist = 2,
        /// <summary>Recolhe itens esquecidos no chao e os devolve ao cair.</summary>
        Looter = 4,
        /// <summary>Enxerga quem esta escondido.</summary>
        Detector = 8,
        /// <summary>De tocaia enquanto esta sossegado: quase nao se ve e nao da para mirar nele ate chegar perto.</summary>
        Lurker = 16
    }

    public enum MonsterState { Idle, Wander, Chase, Attack, Return, Dead }

    /// <summary>O que o monstro percebe do alvo neste instante.</summary>
    public struct Senses { public float distance, range, fromHome; public bool alive, hidden, unreachable; }

    /// <summary>Maquina de estados do monstro. Recebe apenas distancias e tempo; quem move e anima e o MonsterController.</summary>
    public class MonsterMind
    {
        public const float LookEvery = 0.5f, GiveUpAfter = 5f, ShortRest = 2f, LongRest = 6f, HomeRadius = 1f, ChaseSight = 2.5f, FarSight = 10f;

        private readonly MonsterTraits traits;
        private readonly float sight, leash;
        private readonly IDice dice;
        private float look, rest, stuck;
        private bool deaf; // desistiu de quem nao alcanca: ate chegar em casa, golpes nao o chamam de volta

        public MonsterState State { get; private set; }
        public bool Calm => State == MonsterState.Idle || State == MonsterState.Wander;

        public MonsterMind(MonsterTraits traits, float sight, float leash, IDice dice) { this.traits = traits; this.sight = sight; this.leash = leash; this.dice = dice; Rest(); }

        /// <summary>Fica parado por alguns segundos sorteados antes do proximo passeio.</summary>
        public void Rest() { State = MonsterState.Idle; rest = ShortRest + (LongRest - ShortRest) * dice.Roll(); }

        /// <summary>Levou um golpe: parte para cima, mesmo se ja estava voltando para casa. Mais golpes nao reiniciam a paciencia de quem nao alcanca o atirador, para ninguem cacar em seguranca do outro lado do rio.</summary>
        public void Provoke() { if (State == MonsterState.Dead || State == MonsterState.Attack || State == MonsterState.Chase || deaf) return; State = MonsterState.Chase; stuck = 0f; }

        /// <summary>Um vizinho pediu ajuda. So atende quem esta sossegado.</summary>
        public bool Answer() { if (!Calm) return false; Provoke(); return true; }

        public void Die() => State = MonsterState.Dead;

        public MonsterState Decide(float seconds, Senses s)
        {
            bool sees = s.alive && (!s.hidden || (traits & MonsterTraits.Detector) != 0);
            if (State == MonsterState.Dead) return State;
            if (State == MonsterState.Return) { if (s.fromHome > HomeRadius) return State; deaf = false; Rest(); }
            if (Calm)
            {
                if ((traits & MonsterTraits.Aggressive) != 0 && (look -= seconds) <= 0f)
                {
                    look = LookEvery;
                    if (sees && s.distance <= sight) Provoke();
                }
                if (Calm)
                {
                    if (State == MonsterState.Idle && (rest -= seconds) <= 0f) State = MonsterState.Wander;
                    return State;
                }
            }
            if (!sees || s.fromHome > leash || s.distance > Math.Max(sight * ChaseSight, FarSight)) return State = MonsterState.Return;
            if (s.distance <= s.range) { stuck = 0f; return State = MonsterState.Attack; }
            stuck = s.unreachable ? stuck + seconds : 0f;
            deaf = stuck >= GiveUpAfter;
            return State = deaf ? MonsterState.Return : MonsterState.Chase;
        }
    }
}
