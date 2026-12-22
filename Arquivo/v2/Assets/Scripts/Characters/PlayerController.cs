using UnityEngine;

namespace Solverde
{
    /// <summary>Movimento por clique (ou botao segurado) e conversa com NPCs.</summary>
    [RequireComponent(typeof(PathMover))]
    public class PlayerController : MonoBehaviour
    {
        private const float TalkDistance = 1.45f, HoldInterval = 0.22f;

        [SerializeField] private SpriteLoop clickMarker;
        [SerializeField] private Hud hud;

        public static Transform Current { get; private set; }

        private PathMover mover;
        private Camera cam;
        private NpcController target;
        private bool holding;
        private float holdTimer;

        public void Setup(SpriteLoop marker, Hud overlay) { clickMarker = marker; hud = overlay; }
        private void Awake() { mover = GetComponent<PathMover>(); cam = Camera.main; Current = transform; }

        private void Update()
        {
            Vector2 pointer = cam.ScreenToWorldPoint(GameInput.Pointer);
            hud.Hovered = NpcController.At(pointer);

            if (hud.IsTalking)
            {
                if (GameInput.Cancel) hud.CloseDialogue();
                else if (GameInput.ClickDown) hud.Advance();
                return;
            }

            CharacterAction? action = GameInput.DemoAction();
            if (action.HasValue && !mover.Animator.Busy) { mover.Stop(); mover.Animator.Play(action.Value); target = null; return; }
            if (mover.Animator.Busy) return;

            if (GameInput.ClickDown)
            {
                target = hud.Hovered;
                holding = target == null;
                holdTimer = 0f;
                MoveTo(target != null ? (Vector2)target.transform.position + Vector2.down * 0.8f : pointer);
            }
            else if (holding && GameInput.ClickHeld && (holdTimer += Time.deltaTime) > HoldInterval) { holdTimer = 0f; MoveTo(pointer); }
            if (!GameInput.ClickHeld) holding = false;

            if (target != null) TryTalk();
        }

        private void MoveTo(Vector2 point)
        {
            if (!mover.MoveTo(point)) return;
            clickMarker.transform.position = mover.Destination;
            clickMarker.Restart();
        }

        private void TryTalk()
        {
            Vector2 delta = target.transform.position - transform.position;
            if (delta.magnitude > TalkDistance && (mover.IsMoving || delta.magnitude > 2.5f)) { if (!mover.IsMoving) target = null; return; }
            mover.Stop();
            mover.Animator.Face(delta);
            hud.Open(target, transform.position);
            target = null;
        }
    }
}
