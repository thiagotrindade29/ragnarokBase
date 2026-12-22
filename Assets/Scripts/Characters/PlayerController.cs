using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Movimento por clique (ou botao segurado), conversa com NPCs e ataque a monstros.</summary>
    [RequireComponent(typeof(PathMover), typeof(Combatant))]
    public class PlayerController : MonoBehaviour
    {
        private const float TalkDistance = 1.45f, HoldInterval = 0.22f, RepathTime = 0.25f, DefeatPause = 1.2f;

        [SerializeField] private SpriteLoop clickMarker;
        [SerializeField] private Hud hud;

        public static Transform Current { get; private set; }
        public static Combatant Body { get; private set; }
        /// <summary>Monstro que o jogador esta atacando.</summary>
        public Combatant Foe { get; private set; }

        private PathMover mover;
        private NpcController target;
        private Vector2? queued; // clique dado no meio de um golpe
        private bool holding, demo;
        private float holdTimer, repath, demoTime, defeatedFor;

        public void Setup(SpriteLoop marker, Hud overlay) { clickMarker = marker; hud = overlay; }

        private void Awake()
        {
            mover = GetComponent<PathMover>();
            Current = transform;
            Body = GetComponent<Combatant>();
            Body.Setup("Aventureiro", 1.6f, new Fighter(Progress.Hero.Stats, Progress.Hp));
            SceneTravel.Arrive(transform, GetComponent<CharacterAnimator>());
        }

        private void Update()
        {
            Progress.Tick(Time.deltaTime);
            Vector2 pointer = WorldView.Current.ScreenToWorld(GameInput.Pointer);
            hud.Hovered = NpcController.At(pointer);
            hud.HoveredMonster = hud.Hovered == null ? MonsterController.At(pointer) : null;

            if (SceneTravel.Busy) { mover.Stop(); return; }
            if (Body.Dead) { Defeated(); return; }

            if (hud.IsTalking)
            {
                if (GameInput.Cancel) hud.CloseDialogue();
                else if (GameInput.ClickDown) hud.Advance();
                return;
            }
            if (Demonstrating()) return;

            if (GameInput.Cancel) { Foe = null; target = null; mover.Stop(); }
            if (GameInput.ClickDown) Click(pointer);
            else if (holding && GameInput.ClickHeld && (holdTimer += Time.deltaTime) > HoldInterval) { holdTimer = 0f; queued = pointer; }
            if (!GameInput.ClickHeld) holding = false;

            if (Body.IsActing) return;
            if (queued.HasValue) { MoveTo(queued.Value); queued = null; }
            if (target != null) TryTalk();
            else if (Foe != null) Fight();
        }

        private void Click(Vector2 pointer)
        {
            target = hud.Hovered;
            Foe = hud.HoveredMonster != null ? hud.HoveredMonster.Body : null;
            holding = target == null && Foe == null;
            holdTimer = repath = 0f;
            queued = Foe != null ? (Vector2?)null : target != null ? (Vector2)target.transform.position + Vector2.down * 0.8f : pointer;
        }

        private void MoveTo(Vector2 point)
        {
            if (!mover.MoveTo(point)) return;
            clickMarker.transform.position = mover.Destination;
            clickMarker.Restart();
        }

        private void Fight()
        {
            if (Foe.Dead) { Foe = null; return; }
            Vector2 delta = Foe.Position - Body.Position;
            float range = Body.Fighter.Stats.range;
            if (delta.magnitude <= range)
            {
                if (mover.IsMoving) mover.Stop();
                Body.TryStrike(Foe);
            }
            else if ((repath -= Time.deltaTime) <= 0f) { repath = RepathTime; mover.MoveTo(Foe.Position - delta.normalized * (range * 0.75f)); }
        }

        private void Defeated()
        {
            Foe = null; target = null; queued = null;
            defeatedFor += Time.deltaTime;
            hud.ShowDefeat = defeatedFor > DefeatPause;
            if (hud.ShowDefeat && GameInput.ClickDown) SceneTravel.WakeInCity();
        }

        /// <summary>Teclas 1 a 4 mostram as animacoes, so em mapas sem monstros.</summary>
        private bool Demonstrating()
        {
            if (demo) { demo = (demoTime += Time.deltaTime) < 0.1f || mover.Animator.Busy; return demo; }
            CharacterAction? action = WorldMap.Current.HasMonsters ? null : GameInput.DemoAction();
            if (!action.HasValue || mover.Animator.Busy) return false;
            mover.Stop();
            mover.Animator.Play(action.Value);
            target = null; queued = null;
            demo = true; demoTime = 0f;
            return true;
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
