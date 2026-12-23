using System;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>
    /// Aparencia do jogador: o Guerreiro, com o escudo visivel quando ha um equipado. O Aprendiz veste por enquanto o protagonista anterior, ate ter arte propria.
    /// O protagonista anterior fica como recuperacao: abrir o jogo com -protagonista-anterior o traz de volta, sem mexer no progresso.
    /// </summary>
    [RequireComponent(typeof(CharacterAnimator))]
    public class PlayerLook : MonoBehaviour
    {
        public const string RecoveryOption = "-protagonista-anterior";

        [SerializeField] private RuntimeAnimatorController plain, shielded, previous;

        public static bool UsePrevious { get; set; }

        private CharacterAnimator body;

        public void Setup(RuntimeAnimatorController withoutShield, RuntimeAnimatorController withShield, RuntimeAnimatorController old) { plain = withoutShield; shielded = withShield; previous = old; }

        // o projeto entra em Play sem recarregar o dominio: os estaticos precisam ser definidos aqui
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ReadOption() => UsePrevious = Array.IndexOf(Environment.GetCommandLineArgs(), RecoveryOption) >= 0;

        private void Awake() => body = GetComponent<CharacterAnimator>();
        private void Start() => Apply();
        private void Update() => Apply();

        private void Apply() => body.Swap(UsePrevious || string.IsNullOrEmpty(Progress.Hero.Class.from) ? previous : Progress.Hero.Worn(ItemKind.Shield) != null ? shielded : plain);
    }
}
