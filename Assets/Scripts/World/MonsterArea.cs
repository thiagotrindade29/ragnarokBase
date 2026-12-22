using UnityEngine;

namespace Solverde
{
    /// <summary>Area reservada para monstros. Nesta fase guarda apenas os dados; o surgimento vem com os campos.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class MonsterArea : MonoBehaviour
    {
        public string areaId;
        public string monsterId;
        public int maxAlive;

        private void OnDrawGizmos()
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            Gizmos.color = new Color(0.9f, 0.3f, 0.3f, 0.25f);
            Gizmos.DrawCube(transform.position + (Vector3)box.offset, box.size);
        }
    }
}
