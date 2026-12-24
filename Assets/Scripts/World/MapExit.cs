using System.Collections.Generic;
using UnityEngine;

namespace Solverde
{
    /// <summary>Saida para outro mapa. Dispara quando o jogador entra andando na area.</summary>
    public class MapExit : MonoBehaviour
    {
        public string scene, label;
        public Vector2 arrival; // pixels no mapa de destino
        public int facing;
        public Rect area; // unidades do mundo
        /// <summary>So passa quem tem este nivel ou ja venceu este chefe. 0 = livre.</summary>
        public int level;
        public string slain, refusal;
        public bool Open => Progress.Hero.Level >= level || !string.IsNullOrEmpty(slain) && Progress.Hero.Slew(slain);

        private static readonly List<MapExit> all = new List<MapExit>();
        public static IReadOnlyList<MapExit> All => all;

        private bool armed;

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Update()
        {
            Combatant hero = PlayerController.Body;
            bool inside = area.Contains(hero.Position);
            if (!inside) armed = true;
            else if (armed && !hero.Dead && !SceneTravel.Busy && !Open) { armed = false; Progress.Notices.Enqueue(refusal); }
            else if (armed && !hero.Dead && !SceneTravel.Busy) { armed = false; SceneTravel.Go(scene, arrival, facing, hero.Fighter.Hp); }
        }
    }
}
