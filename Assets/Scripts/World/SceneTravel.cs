using UnityEngine;
using UnityEngine.SceneManagement;

namespace Solverde
{
    /// <summary>Troca de mapa: guarda o ponto de chegada e grava o progresso entre as cenas.</summary>
    public static class SceneTravel
    {
        public const string City = "Solverde_City";

        public static bool Busy { get; private set; }

        private static bool pending;
        private static Vector2 arrival;
        private static int direction;

        // o projeto entra em Play sem recarregar o dominio: os estaticos precisam ser zerados aqui
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() => Busy = pending = false;

        /// <summary>Chegada em pixels do mapa de destino.</summary>
        public static void Go(string scene, Vector2 to, int facing, int hp) { arrival = to; direction = facing; pending = true; Leave(scene, hp); }

        /// <summary>Derrota: acorda na praca com a vida cheia.</summary>
        public static void WakeInCity() => Leave(City, -1);

        private static void Leave(string scene, int hp)
        {
            if (Busy) return;
            Busy = true;
            Progress.SaveForTravel(hp);
            Hud.Current.FadeOut(() => SceneManager.LoadScene(scene));
        }

        /// <summary>Chamado pelo jogador ao nascer na cena nova.</summary>
        public static void Arrive(Transform player, CharacterAnimator animator)
        {
            Busy = false;
            if (!pending) return;
            pending = false;
            player.position = WorldMap.Current.Data.ToWorld(arrival.x, arrival.y);
            animator.StartDirection = direction;
        }
    }
}
