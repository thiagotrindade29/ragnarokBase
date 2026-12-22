namespace Solverde.Rules
{
    public enum MonsterOrder { Idle, Chase, Strike, Return }

    /// <summary>Decide o que o monstro faz. Recebe apenas distancias; quem move e anima e o MonsterController.</summary>
    public class MonsterMind
    {
        private readonly bool aggressive;
        private readonly float sight, leash;
        private bool returning;

        public bool Provoked { get; private set; }

        public MonsterMind(bool aggressive, float sight, float leash) { this.aggressive = aggressive; this.sight = sight; this.leash = leash; }

        public void Provoke() { Provoked = true; returning = false; }

        public MonsterOrder Decide(float toTarget, bool targetAlive, float range, float fromHome)
        {
            if (returning && fromHome > 1f) return MonsterOrder.Return;
            returning = false;
            if (targetAlive && aggressive && toTarget <= sight) Provoked = true;
            if (!Provoked) return MonsterOrder.Idle;
            if (!targetAlive || fromHome > leash || toTarget > sight * 2.5f)
            {
                Provoked = false;
                returning = true;
                return MonsterOrder.Return;
            }
            return toTarget <= range ? MonsterOrder.Strike : MonsterOrder.Chase;
        }
    }
}
