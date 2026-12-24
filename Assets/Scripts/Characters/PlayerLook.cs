using System;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>
    /// Aparencia do jogador: a da classe (o Arqueiro usa o desenho do Aprendiz ate o dele ser aprovado), com o escudo visivel quando ha um equipado.
    /// O protagonista anterior fica como recuperacao: abrir o jogo com -protagonista-anterior o traz de volta, sem mexer no progresso.
    /// </summary>
    [RequireComponent(typeof(CharacterAnimator))]
    public class PlayerLook : MonoBehaviour
    {
        public const string RecoveryOption = "-protagonista-anterior";

        [SerializeField] private RuntimeAnimatorController novice, noviceShielded, plain, shielded, previous;

        public static bool UsePrevious { get; set; }

        private CharacterAnimator body;

        public void Setup(RuntimeAnimatorController novicePlain, RuntimeAnimatorController noviceWithShield, RuntimeAnimatorController warrior, RuntimeAnimatorController warriorWithShield, RuntimeAnimatorController old)
        {
            novice = novicePlain; noviceShielded = noviceWithShield; plain = warrior; shielded = warriorWithShield; previous = old;
        }

        // o projeto entra em Play sem recarregar o dominio: os estaticos precisam ser definidos aqui
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ReadOption() => UsePrevious = Array.IndexOf(Environment.GetCommandLineArgs(), RecoveryOption) >= 0;

        private void Awake() => body = GetComponent<CharacterAnimator>();
        private void Start() => Apply();
        private void Update() => Apply();

        private void Apply()
        {
            bool shield = Progress.Hero.Worn(ItemKind.Shield) != null, first = string.IsNullOrEmpty(Progress.Hero.Class.from) || Progress.Hero.Class.id == "arqueiro";
            body.Swap(UsePrevious ? previous : first ? (shield ? noviceShielded : novice) : shield ? shielded : plain);
        }
    }
}
