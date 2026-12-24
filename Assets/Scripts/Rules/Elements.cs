using System.Collections.Generic;

namespace Solverde.Rules
{
    /// <summary>Elementos: quanto do dano de um golpe passa para cada tipo de alvo. Sem elemento, de qualquer lado, vale 100%.</summary>
    public static class Elements
    {
        public const string Fire = "fogo", Earth = "terra", Wind = "vento", Poison = "veneno", Water = "agua";

        private static readonly Dictionary<(string by, string on), float> table = new Dictionary<(string, string), float>
        {
            { (Fire, Earth), 1.5f }, { (Fire, Water), 0.5f }, { (Earth, Wind), 1.5f }, { (Wind, Earth), 0.5f }, { (Wind, Water), 1.5f }
        };

        public static float Rate(string by, string on) => string.IsNullOrEmpty(by) || string.IsNullOrEmpty(on) || !table.TryGetValue((by, on), out float r) ? 1f : r;

        /// <summary>O elemento que mais machuca este; nulo = nenhum.</summary>
        public static string Weakness(string on) { foreach (var t in table) if (t.Key.on == on && t.Value > 1f) return t.Key.by; return null; }

        public static string Name(string id) { switch (id) { case Fire: return "Fogo"; case Earth: return "Terra"; case Wind: return "Vento"; case Poison: return "Veneno"; case Water: return "Água"; default: return ""; } }
    }
}
