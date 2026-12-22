using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>
    /// Aparencia do jogador. O Guerreiro ainda espera aprovacao: o jogo comeca com o protagonista atual e
    /// a janela do personagem alterna entre os dois. Com o Guerreiro, um escudo equipado aparece no sprite.
    /// </summary>
    [RequireComponent(typeof(CharacterAnimator))]
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] private RuntimeAnimatorController current, warrior, warriorShield;

        /// <summary>Vale ate fechar o jogo.</summary>
        public static bool UseWarrior { get; set; }

        private CharacterAnimator body;

        public void Setup(RuntimeAnimatorController today, RuntimeAnimatorController knight, RuntimeAnimatorController knightShield) { current = today; warrior = knight; warriorShield = knightShield; }

        // o projeto entra em Play sem recarregar o dominio: os estaticos precisam ser zerados aqui
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetChoice() => UseWarrior = false;

        private void Awake() => body = GetComponent<CharacterAnimator>();
        private void Start() => Apply();
        private void Update() => Apply();

        private void Apply() => body.Swap(!UseWarrior ? current : Progress.Hero.Worn(ItemKind.Shield) != null ? warriorShield : warrior);
    }
}
