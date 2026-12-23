using System.Collections.Generic;
using UnityEngine;

namespace Solverde
{
    /// <summary>NPC: nome, placa de comercio, falas e passeio opcional em torno do ponto inicial.</summary>
    [RequireComponent(typeof(PathMover))]
    public class NpcController : MonoBehaviour
    {
        public string displayName;
        public string sign;
        [TextArea] public string[] lines;
        public float wanderRadius;

        private static readonly List<NpcController> all = new List<NpcController>();
        public static IReadOnlyList<NpcController> All => all;

        private PathMover mover;
        private Vector2 home;
        private float rest;
        private bool talking;

        private void Awake() { mover = GetComponent<PathMover>(); home = transform.position; rest = Random.Range(1f, 5f); }
        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        public void BeginTalk(Vector2 speaker) { talking = true; mover.Stop(); mover.Animator.Face(speaker - (Vector2)transform.position); }
        public void EndTalk() => talking = false;

        private void Update()
        {
            if (talking || wanderRadius <= 0f || mover.IsMoving || (rest -= Time.deltaTime) > 0f) return;
            rest = Random.Range(2f, 8f);
            Vector2 point = home + Vector2.Scale(Random.insideUnitCircle, new Vector2(1f, 0.7f)) * wanderRadius;
            if (!WorldMap.Current.IsBlocked(point)) mover.MoveTo(point);
        }

        /// <summary>NPC sob o cursor; em sobreposicao vence o que esta na frente.</summary>
        public static NpcController At(Vector2 p)
        {
            NpcController best = null;
            foreach (NpcController n in all)
            {
                Vector2 d = p - (Vector2)n.transform.position;
                if (Mathf.Abs(d.x) < 0.47f * CharacterAnimator.Scale && d.y > -0.12f * CharacterAnimator.Scale && d.y < 1.7f * CharacterAnimator.Scale && (best == null || n.transform.position.y < best.transform.position.y)) best = n;
            }
            return best;
        }
    }
}
