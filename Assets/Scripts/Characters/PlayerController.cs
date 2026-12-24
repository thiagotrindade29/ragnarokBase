using System.Linq;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Movimento por clique (ou botao segurado), conversa com NPCs, ataque a monstros e coleta de itens.</summary>
    [RequireComponent(typeof(PathMover), typeof(Combatant))]
    public class PlayerController : MonoBehaviour
    {
        private const float TalkDistance = 1.45f, HoldInterval = 0.22f, RepathTime = 0.25f, DefeatPause = 1.2f, GrabDistance = 0.6f;

        [SerializeField] private SpriteLoop clickMarker;
        [SerializeField] private Hud hud;

        public static Transform Current { get; private set; }
        public static Combatant Body { get; private set; }
        /// <summary>Monstro que o jogador esta atacando.</summary>
        public Combatant Foe { get; private set; }

        private PathMover mover;
        private NpcController target;
        private LootDrop loot;
        private Vector2? queued; // clique dado no meio de um golpe
        private bool holding, demo;
        private float holdTimer, repath, demoTime, defeatedFor;
        private SkillDef wanted; // habilidade pedida, esperando a vez ou o alcance
        private bool feigning;
        private SkillDef aiming; // habilidade de area esperando o jogador escolher o lugar
        private Vector2 spot;
        private SpriteRenderer sight;
        /// <summary>Escolhendo o lugar de uma habilidade de area.</summary>
        public bool Aiming => aiming != null;
        public bool Seated => Body.Fighter.Seated;

        public void Setup(SpriteLoop marker, Hud overlay) { clickMarker = marker; hud = overlay; }

        private void Awake()
        {
            mover = GetComponent<PathMover>();
            Current = transform;
            Body = GetComponent<Combatant>();
            Body.Setup("Aventureiro", 1.6f * CharacterAnimator.Scale, new Fighter(Progress.Hero.Stats, Progress.Hp, Progress.Energy));
            Body.Rivals = reach => MonsterController.All.Where(m => !m.Body.Dead && !m.Body.Sheltered && Vector2.Distance(m.Body.Position, Body.Position) <= reach).Select(m => m.Body);
            gameObject.AddComponent<SkillEffects>();
            gameObject.AddComponent<MobEffects>();
            gameObject.AddComponent<Fx>();
            gameObject.AddComponent<Arrows>();
            Body.Quiver = Progress.Shoot;
            Body.Crafted += Progress.Carve;
            Body.Attacked += (by, damage) => StandUp();
            SceneTravel.Arrive(transform, GetComponent<CharacterAnimator>());
        }

        private void Update()
        {
            Progress.Tick(Time.deltaTime);
            Vector2 pointer = WorldView.Current.ScreenToWorld(GameInput.Pointer);
            bool covered = hud.Windows.Covers(GameInput.Pointer);
            hud.Hovered = covered ? null : NpcController.At(pointer);
            hud.HoveredMonster = !covered && hud.Hovered == null ? MonsterController.At(pointer) : null;
            hud.HoveredLoot = !covered && hud.Hovered == null && hud.HoveredMonster == null ? LootDrop.At(pointer) : null;

            hud.Windows.Hold(GameInput.Pointer, GameInput.ClickDown || GameInput.ClickHeld);
            if (SceneTravel.Busy) { mover.Stop(); return; }
            if (Body.Dead) { Defeated(); return; }
            Aim(pointer, covered);

            if (hud.IsTalking)
            {
                if (GameInput.Cancel) hud.CloseDialogue();
                else if (GameInput.ClickDown) hud.Advance();
                return;
            }
            if (hud.Windows.Modal)
            {
                if (GameInput.Cancel) hud.Windows.Close();
                else if (GameInput.ClickDown) hud.Windows.Click(GameInput.Pointer);
                return;
            }
            if (GameInput.Bag) hud.Windows.ToggleBag();
            if (GameInput.Character) hud.Windows.ToggleCharacter();
            if (GameInput.Skills) hud.Windows.ToggleSkills();
            if (GameInput.Potion) Progress.Drink();
            if (GameInput.Cast > 0) Use(Progress.InBar(GameInput.Cast - 1));
            if (GameInput.Sit) ToggleSit();
            if (feigning && !Body.Hidden) StandUp(); // o tempo de fingir acabou
            if (Demonstrating()) return;

            if (aiming != null && (GameInput.Cancel || GameInput.Back)) aiming = null;
            else if (GameInput.Cancel && hud.Windows.Open) hud.Windows.Close();
            else if (GameInput.Cancel) { Foe = null; target = null; loot = null; wanted = null; mover.Stop(); }
            if (GameInput.ClickDown && !hud.Windows.Click(GameInput.Pointer)) { if (aiming != null) Confirm(pointer); else Click(pointer); }
            else if (holding && GameInput.ClickHeld && (holdTimer += Time.deltaTime) > HoldInterval) { holdTimer = 0f; queued = pointer; }
            if (!GameInput.ClickHeld) holding = false;

            if (Body.IsActing || Body.Fighter.Stunned) return;
            if (wanted != null && Casting()) return;
            if (queued.HasValue) { MoveTo(queued.Value); queued = null; }
            if (target != null) TryTalk();
            else if (loot != null) TryGrab();
            else if (Foe != null) Fight();
        }

        /// <summary>Senta para descansar ou levanta. So quem aprendeu as Nocoes sabe.</summary>
        public void ToggleSit()
        {
            if (Seated || feigning) { StandUp(); return; }
            if (Progress.Hero.Stats.rest <= 0f) { Progress.Notices.Enqueue("Aprenda Noções de Viagem para se sentar (K)."); return; }
            if (Body.IsActing || Body.Dead) return;
            Foe = null; target = null; loot = null; queued = null; wanted = null;
            mover.Stop();
            Body.Fighter.Seated = true;
            mover.Animator.Sit();
        }

        /// <summary>Qualquer ordem, ou um golpe, tira do descanso e do fingimento.</summary>
        private void StandUp()
        {
            if (!Seated && !feigning) return;
            foreach (Effect e in Body.Fighter.Effects.Where(e => e.Hide).ToArray()) Body.Fighter.End(e.Id);
            Body.Fighter.Seated = feigning = false;
            mover.Animator.Rise();
        }

        private void Click(Vector2 pointer)
        {
            StandUp();
            target = hud.Hovered;
            if (wanted != null && Aimed(wanted)) wanted = null; // mudou de ideia
            Foe = hud.HoveredMonster != null ? hud.HoveredMonster.Body : null;
            loot = hud.HoveredLoot;
            holding = target == null && Foe == null && loot == null;
            holdTimer = repath = 0f;
            queued = Foe != null ? (Vector2?)null : target != null ? (Vector2)target.transform.position + Vector2.down * 0.8f : loot != null ? loot.Position : pointer;
        }

        private void MoveTo(Vector2 point)
        {
            if (!mover.MoveTo(point)) return;
            clickMarker.transform.position = mover.Destination;
            clickMarker.Restart();
        }

        /// <summary>Pedido de habilidade, por tecla ou pela barra. Recusas viram aviso; o resto espera o golpe atual acabar.</summary>
        public void Use(SkillDef skill)
        {
            if (skill == null || Body.Dead || SceneTravel.Busy) return;
            Refusal no = Progress.Hero.CanUse(skill);
            if (no == Refusal.None) no = Body.Fighter.CanCast(skill.id, Progress.Hero.Skills.Current(skill));
            if (no == Refusal.NoArrows) { OutOfArrows(); return; }
            if (no != Refusal.None) { Progress.Notices.Enqueue(Progress.Explain(no)); return; }
            if (skill.use == SkillUse.Rain) { StandUp(); aiming = aiming == skill ? null : skill; return; }
            aiming = null;
            if (Aimed(skill))
            {
                if ((Foe == null || Foe.Dead) && hud.HoveredMonster != null) Foe = hud.HoveredMonster.Body;
                if (Foe == null || Foe.Dead) { Progress.Notices.Enqueue("Escolha um inimigo primeiro."); return; }
                target = null; loot = null; queued = null; repath = 0f;
            }
            StandUp();
            wanted = skill;
        }

        private static bool Aimed(SkillDef s) => s.use == SkillUse.Strike || s.use == SkillUse.Dare || s.use == SkillUse.Shot;

        // ---------- mira no chao
        /// <summary>A area se encaixa nos tiles do mapa.</summary>
        private static Vector2 Snap(Vector2 p) => new Vector2(Mathf.Floor(p.x) + 0.5f, Mathf.Floor(p.y) + 0.5f);

        private bool CanAim(Vector2 at)
        {
            Vector2 d = at - Body.Position;
            return Ground.Tiles(d.x, d.y) <= Body.Fighter.Stats.range + 0.5f && WorldMap.Current.Sees(Body.Position, at);
        }

        /// <summary>Mostra os quadros que serao atingidos: verdes se da para atirar ali, vermelhos se nao.</summary>
        private void Aim(Vector2 pointer, bool covered)
        {
            if (aiming != null && Progress.Hero.CanUse(aiming) != Refusal.None) aiming = null;
            if (sight == null)
            {
                if (aiming == null) return;
                sight = new GameObject("Mira").AddComponent<SpriteRenderer>();
                sight.sprite = SkillArt.Current.aim[0];
                sight.sharedMaterial = SkillArt.Current.material;
                sight.sortingLayerName = Layers.LowPlants;
                sight.sortingOrder = 7;
            }
            sight.enabled = aiming != null && !covered && !hud.Windows.Modal && !hud.IsTalking;
            if (!sight.enabled) return;
            sight.transform.position = Snap(pointer);
            sight.color = CanAim(Snap(pointer)) ? Fx.Green : Fx.Red;
        }

        private void Confirm(Vector2 pointer)
        {
            if (!CanAim(Snap(pointer))) { Progress.Notices.Enqueue("Longe demais ou com algo no caminho."); return; }
            spot = Snap(pointer);
            wanted = aiming;
            aiming = null;
            queued = null;
            mover.Stop();
        }

        private void OutOfArrows()
        {
            hud.Float(Body.Position + Vector2.up * (Body.Height + 0.3f), "Sem flechas!", Fx.Red, 14f);
            Progress.Notices.Enqueue("Sem flechas! O Tarin vende e o Dorn fabrica.");
        }

        /// <summary>Posturas, brados e giros saem onde o jogador esta. Golpes continuam em Fight, que cuida do alcance.</summary>
        private bool Casting()
        {
            if (Aimed(wanted)) { if (Foe == null || Foe.Dead) wanted = null; return false; }
            if (wanted.use == SkillUse.Rain) { if (!Body.TryCast(wanted, Progress.Hero.Skills.Current(wanted), spot)) return false; wanted = null; return true; }
            if (!Body.TryCast(wanted, Progress.Hero.Skills.Current(wanted), Foe != null && !Foe.Dead ? Foe : null)) return false;
            if (wanted.use == SkillUse.Feign) { Foe = null; queued = null; feigning = true; mover.Animator.Lie(); }
            wanted = null;
            return true;
        }

        private void Fight()
        {
            if (Foe.Dead) { Foe = null; return; }
            Vector2 delta = Foe.Position - Body.Position;
            bool dare = wanted != null && wanted.use == SkillUse.Dare, far = Body.Fighter.Stats.Ranged && !dare;
            float range = dare ? wanted.radius : Body.Fighter.Stats.range;
            if (Progress.Hero.Archery && !dare && Progress.Hero.Arrow == null) { Foe = null; wanted = null; mover.Stop(); OutOfArrows(); return; }
            if (dare ? delta.magnitude <= range : Body.Reaches(Foe))
            {
                if (mover.IsMoving) mover.Stop();
                if (wanted == null) Body.TryStrike(Foe);
                else if (Body.TryCast(wanted, Progress.Hero.Skills.Current(wanted), Foe)) wanted = null;
            }
            else if ((repath -= Time.deltaTime) <= 0f) { repath = RepathTime; mover.MoveTo(far ? Foe.Position : Foe.Position - delta.normalized * (range * 0.75f)); } // de longe, anda ate ter alcance e linha de tiro
        }

        private void Defeated()
        {
            Foe = null; wanted = null; aiming = null; target = null; loot = null; queued = null; Body.Fighter.Seated = feigning = false;
            if (sight != null) sight.enabled = false;
            hud.Windows.Close();
            defeatedFor += Time.deltaTime;
            hud.ShowDefeat = defeatedFor > DefeatPause;
            if (hud.ShowDefeat && GameInput.ClickDown) SceneTravel.WakeInCity();
        }

        /// <summary>Teclas F1 a F4 mostram as animacoes, so em mapas sem monstros.</summary>
        private bool Demonstrating()
        {
            if (demo) { demo = (demoTime += Time.deltaTime) < 0.1f || mover.Animator.Busy; return demo; }
            CharacterAction? action = WorldMap.Current.HasMonsters ? null : GameInput.DemoAction();
            if (!action.HasValue || mover.Animator.Busy) return false;
            StandUp();
            mover.Stop();
            mover.Animator.Play(action.Value);
            target = null; queued = null;
            demo = true; demoTime = 0f;
            return true;
        }

        private void TryGrab()
        {
            bool near = Vector2.Distance(loot.Position, Body.Position) <= GrabDistance;
            if (!near && mover.IsMoving) return;
            if (near) { mover.Stop(); loot.Take(); }
            loot = null;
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
