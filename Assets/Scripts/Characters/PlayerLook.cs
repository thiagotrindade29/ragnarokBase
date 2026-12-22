using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Aparencia do jogador: o Guerreiro, com o escudo visivel quando ha um equipado.</summary>
    [RequireComponent(typeof(CharacterAnimator))]
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] private RuntimeAnimatorController plain, shielded;

        private CharacterAnimator body;

        public void Setup(RuntimeAnimatorController withoutShield, RuntimeAnimatorController withShield) { plain = withoutShield; shielded = withShield; }

        private void Awake() => body = GetComponent<CharacterAnimator>();
        private void Start() => Apply();
        private void Update() => Apply();

        private void Apply() => body.Swap(Progress.Hero.Worn(ItemKind.Shield) != null ? shielded : plain);
    }
}
