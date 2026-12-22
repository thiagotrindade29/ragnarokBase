using System.Collections.Generic;
using UnityEngine;

namespace Solverde
{
    /// <summary>Mantem ate maxAlive monstros vivos dentro da area, repondo os derrotados depois de um tempo.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class MonsterArea : MonoBehaviour
    {
        private const float HeroClearance = 6f, Spacing = 1.6f;

        public string areaId;
        public string monsterId;
        public int maxAlive;
        public GameObject prefab;

        private MonsterData data;
        private readonly List<float> queue = new List<float>(); // segundos ate cada retorno
        private Bounds bounds;

        private void Start()
        {
            data = CombatData.Load().Monster(monsterId);
            bounds = GetComponent<BoxCollider2D>().bounds;
            for (int i = 0; i < maxAlive; i++) if (!Spawn()) queue.Add(1f);
        }

        private void Update()
        {
            for (int i = queue.Count - 1; i >= 0; i--)
                if ((queue[i] -= Time.deltaTime) <= 0f && Spawn()) queue.RemoveAt(i);
        }

        private bool Spawn()
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                var p = new Vector2(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y, bounds.max.y));
                if (WorldMap.Current.IsBlocked(p) || Vector2.Distance(p, PlayerController.Body.Position) < HeroClearance || Crowded(p)) continue;
                GameObject go = Instantiate(prefab, p, Quaternion.identity, transform);
                go.GetComponent<MonsterController>().Setup(data);
                go.GetComponent<Combatant>().Died += () => queue.Add(data.respawn);
                return true;
            }
            return false;
        }

        /// <summary>Ja existe um monstro vivo colado neste ponto.</summary>
        private static bool Crowded(Vector2 p)
        {
            foreach (MonsterController m in MonsterController.All) if (!m.Body.Dead && Vector2.Distance(p, m.Body.Position) < Spacing) return true;
            return false;
        }

        private void OnDrawGizmos()
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            Gizmos.color = new Color(0.9f, 0.3f, 0.3f, 0.25f);
            Gizmos.DrawCube(transform.position + (Vector3)box.offset, box.size);
        }
    }
}
