using System.Collections.Generic;
using UnityEngine;

namespace Solverde
{
    /// <summary>
    /// Dono dos monstros de uma area: mantem ate maxAlive vivos e repoe cada derrotado no seu proprio tempo.
    /// A ausencia de um chefe vale para a sessao toda, senao bastaria sair e entrar no mapa para ele voltar.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class MonsterArea : MonoBehaviour
    {
        private const float HeroClearance = 6f, Spacing = 1.6f;

        public string areaId;
        public string monsterId;
        public int maxAlive;
        public GameObject prefab;

        /// <summary>Hora em que cada chefe derrotado volta, por area.</summary>
        private static readonly Dictionary<string, float> away = new Dictionary<string, float>();

        private MonsterData data;
        private readonly List<float> queue = new List<float>(); // segundos ate cada retorno
        private Bounds bounds;

        private void Start()
        {
            data = CombatData.Load().Monster(monsterId);
            bounds = GetComponent<BoxCollider2D>().bounds;
            for (int i = 0; i < maxAlive; i++)
                if (data.boss && away.TryGetValue(areaId, out float back) && back > Time.time) queue.Add(back - Time.time);
                else if (!Spawn(false)) queue.Add(1f);
        }

        private void Update()
        {
            for (int i = queue.Count - 1; i >= 0; i--)
                if ((queue[i] -= Time.deltaTime) <= 0f && Spawn(true)) queue.RemoveAt(i);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() => away.Clear();

        private void Lost()
        {
            queue.Add(data.respawn);
            if (data.boss) away[areaId] = Time.time + data.respawn;
        }

        private bool Spawn(bool fresh)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                var p = new Vector2(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y, bounds.max.y));
                if (WorldMap.Current.IsBlocked(p) || Vector2.Distance(p, PlayerController.Body.Position) < HeroClearance || Crowded(p)) continue;
                GameObject go = Instantiate(prefab, p, Quaternion.identity, transform);
                go.GetComponent<MonsterController>().Setup(data, fresh);
                go.GetComponent<Combatant>().Died += Lost;
                if (fresh && data.boss) Progress.Notices.Enqueue($"O {data.name} voltou à sua clareira.");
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
