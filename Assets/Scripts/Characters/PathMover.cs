using System.Collections.Generic;
using UnityEngine;

namespace Solverde
{
    /// <summary>Anda por um caminho do WorldMap. Usado pelo jogador e pelos NPCs.</summary>
    [RequireComponent(typeof(CharacterAnimator))]
    public class PathMover : MonoBehaviour
    {
        [SerializeField, Tooltip("Tiles por segundo")] private float speed = 3.9f;
        private readonly List<Vector2> path = new List<Vector2>();
        private int step;

        public CharacterAnimator Animator { get; private set; }
        public float Speed { set => speed = value; }
        private float dragged;
        /// <summary>Um golpe atrapalha os passos por um instante.</summary>
        public void Stumble(float seconds) => dragged = Time.time + seconds;
        public bool IsMoving => step < path.Count;
        public Vector2 Destination => path.Count > 0 ? path[path.Count - 1] : (Vector2)transform.position;

        private void Awake() => Animator = GetComponent<CharacterAnimator>();

        /// <summary>Quanto falta andar no caminho atual, em tiles.</summary>
        public float Remaining
        {
            get
            {
                float sum = 0f;
                Vector2 at = transform.position;
                for (int i = step; i < path.Count; i++) { sum += Vector2.Distance(at, path[i]); at = path[i]; }
                return sum;
            }
        }

        public bool MoveTo(Vector2 point) { step = 0; return WorldMap.Current.FindPath(transform.position, point, path); }
        public void Stop() { path.Clear(); step = 0; Animator.SetMoving(false); }

        private void Update()
        {
            if (!IsMoving) { Animator.SetMoving(false); return; }
            Vector2 position = transform.position, target = path[step], delta = target - position;
            float distance = delta.magnitude, move = speed * (Time.time < dragged ? 0.45f : 1f) * Time.deltaTime;
            if (distance > 0.02f) Animator.Face(delta);
            if (distance <= move) { transform.position = target; step++; }
            else transform.position = position + delta / distance * move;
            Animator.SetMoving(true);
        }
    }
}
