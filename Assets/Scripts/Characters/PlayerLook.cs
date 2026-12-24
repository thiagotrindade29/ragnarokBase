using System;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>
    /// Aparencia do jogador: a da classe, com o escudo visivel quando ha um equipado (o Arqueiro nao usa escudo).
    /// O protagonista anterior fica como recuperacao: abrir o jogo com -protagonista-anterior o traz de volta, sem mexer no progresso.
    /// </summary>
    [RequireComponent(typeof(CharacterAnimator))]
    public class PlayerLook : MonoBehaviour
    {
        public const string RecoveryOption = "-protagonista-anterior";

        [SerializeField] private RuntimeAnimatorController novice, noviceShielded, plain, shielded, archer, previous;

        public static bool UsePrevious { get; set; }

        private CharacterAnimator body;

        public void Setup(RuntimeAnimatorController novicePlain, RuntimeAnimatorController noviceWithShield, RuntimeAnimatorController warrior, RuntimeAnimatorController warriorWithShield, RuntimeAnimatorController bowman, RuntimeAnimatorController old)
        {
            novice = novicePlain; noviceShielded = noviceWithShield; plain = warrior; shielded = warriorWithShield; archer = bowman; previous = old;
        }

        // o projeto entra em Play sem recarregar o dominio: os estaticos precisam ser definidos aqui
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ReadOption() => UsePrevious = Array.IndexOf(Environment.GetCommandLineArgs(), RecoveryOption) >= 0;

        private void Awake() => body = GetComponent<CharacterAnimator>();
        private void Start() => Apply();
        private void Update() => Apply();

        private void Apply()
        {
            bool shield = Progress.Hero.Worn(ItemKind.Shield) != null, first = string.IsNullOrEmpty(Progress.Hero.Class.from);
            body.Swap(UsePrevious ? previous : Progress.Hero.Class.id == "arqueiro" ? archer : first ? (shield ? noviceShielded : novice) : shield ? shielded : plain);
        }
    }
}
