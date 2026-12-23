using UnityEngine;

namespace Solverde
{
    public enum CharacterAction { Attack, Skill, Hit, Death }

    /// <summary>Ponte com o Animator: Idle, Walk, Attack, Hit, Death e Skill, cada um em 8 direcoes.</summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterAnimator : MonoBehaviour
    {
        /// <summary>
        /// Tamanho desenhado de herois, NPCs e monstros em relacao a arte original. Igual a SCALE em Tools/PixelForge/characters.mjs.
        /// So afeta o que se ve e a area de clique: alcance, velocidade e colisao nao mudam.
        /// </summary>
        public const float Scale = 1.25f;

        // Ordem das linhas nos spritesheets: S, SW, W, NW, N, NE, E, SE
        public static readonly Vector2[] Directions =
        {
            new Vector2(0f, -1f), new Vector2(-0.7071f, -0.7071f), new Vector2(-1f, 0f), new Vector2(-0.7071f, 0.7071f),
            new Vector2(0f, 1f), new Vector2(0.7071f, 0.7071f), new Vector2(1f, 0f), new Vector2(0.7071f, -0.7071f)
        };

        private static readonly int DirX = Animator.StringToHash("DirX"), DirY = Animator.StringToHash("DirY"), Moving = Animator.StringToHash("Moving"), Dead = Animator.StringToHash("Dead");

        [SerializeField, Range(0, 7)] private int startDirection;
        private Animator animator;

        public int StartDirection { set => startDirection = value; }
        public bool Busy { get { AnimatorStateInfo s = animator.GetCurrentAnimatorStateInfo(0); return animator.IsInTransition(0) || !s.IsName("Idle") && !s.IsName("Walk"); } }

        private void Awake() => animator = GetComponent<Animator>();
        private void Start() => SetDirection(startDirection);

        public void Face(Vector2 delta)
        {
            if (delta.sqrMagnitude < 1e-6f) return;
            int index = Mathf.RoundToInt(Mathf.Atan2(-delta.x, -delta.y) / (Mathf.PI / 4f));
            SetDirection((index + 8) % 8);
        }

        /// <summary>Troca o conjunto de sprites sem perder direcao nem estado.</summary>
        public void Swap(RuntimeAnimatorController look)
        {
            if (animator.runtimeAnimatorController == look) return;
            float x = animator.GetFloat(DirX), y = animator.GetFloat(DirY);
            bool moving = animator.GetBool(Moving), dead = animator.GetBool(Dead);
            animator.runtimeAnimatorController = look;
            animator.SetFloat(DirX, x);
            animator.SetFloat(DirY, y);
            animator.SetBool(Moving, moving);
            if (dead) Die();
        }

        private void SetDirection(int index)
        {
            animator.SetFloat(DirX, Directions[index].x);
            animator.SetFloat(DirY, Directions[index].y);
        }

        public void SetMoving(bool value) => animator.SetBool(Moving, value);
        public void Play(CharacterAction action) => animator.SetTrigger(action.ToString());
        /// <summary>Cai e permanece caido.</summary>
        public void Die() { animator.ResetTrigger("Attack"); animator.ResetTrigger("Hit"); animator.SetBool(Dead, true); Play(CharacterAction.Death); }
    }
}
