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

        /// <summary>Momento da queda usado como pose: sentado e estendido no chao.</summary>
        public const float SitPose = 0.5f, LiePose = 0.95f;
        private float pose = -1f, frozen;
        public bool Posing => pose >= 0f;

        /// <summary>Segura um quadro da queda ate <see cref="Rise"/>.</summary>
        public void Pose(float moment) { pose = moment; animator.SetBool(Moving, false); Hold(); }
        public void Rise() { if (!Posing) return; pose = -1f; animator.speed = 1f; animator.Play("Idle", 0, 0f); }
        private void Hold() { animator.Play("Death", 0, pose); animator.Update(0f); animator.speed = 0f; }

        /// <summary>Congela a animacao por um instante, no impacto de um golpe.</summary>
        public void Freeze(float seconds) { if (Posing) return; frozen = Mathf.Max(frozen, seconds); animator.speed = 0f; enabled = true; }
        private void Update()
        {
            if (frozen <= 0f) { enabled = false; return; }
            if ((frozen -= Time.deltaTime) <= 0f && !Posing) animator.speed = 1f;
        }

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
            if (Posing) Hold();
        }

        private void SetDirection(int index)
        {
            animator.SetFloat(DirX, Directions[index].x);
            animator.SetFloat(DirY, Directions[index].y);
        }

        public void SetMoving(bool value) => animator.SetBool(Moving, value && !Posing);
        public void Play(CharacterAction action) { Rise(); animator.SetTrigger(action.ToString()); }
        /// <summary>Cai e permanece caido.</summary>
        public void Die() { animator.ResetTrigger("Attack"); animator.ResetTrigger("Hit"); animator.SetBool(Dead, true); Play(CharacterAction.Death); }
    }
}
