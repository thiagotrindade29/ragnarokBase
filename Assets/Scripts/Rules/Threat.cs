using System.Collections.Generic;

namespace Solverde.Rules
{
    /// <summary>De quem o monstro tem mais raiva. O alvo so muda quando outro causa muito mais dano, ou provoca.</summary>
    public class Threat<T> where T : class
    {
        public const float Margin = 1.5f;

        private readonly Dictionary<T, float> pain = new Dictionary<T, float>();
        private readonly float floor;

        public T Target { get; private set; }

        /// <param name="floor">Dano minimo a mais para roubar a atencao; evita troca por um arranhao.</param>
        public Threat(float floor) => this.floor = floor;

        private float Of(T who) => who != null && pain.TryGetValue(who, out float p) ? p : 0f;

        /// <summary>Viu alguem ou foi chamado: so vale se ainda nao tem alvo.</summary>
        public void Notice(T who) => Target ??= who;

        public void Hurt(T who, float damage)
        {
            if (who == null) return;
            pain[who] = Of(who) + damage;
            if (Target == null || who != Target && pain[who] > Of(Target) * Margin + floor) Target = who;
        }

        public void Taunt(T who)
        {
            if (who == null) return;
            foreach (float p in new List<float>(pain.Values)) if (p > Of(who)) pain[who] = p;
            Target = who;
        }

        public void Forget() { pain.Clear(); Target = null; }
    }
}
