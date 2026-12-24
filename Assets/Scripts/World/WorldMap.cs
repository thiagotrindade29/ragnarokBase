using System.Collections.Generic;
using UnityEngine;

namespace Solverde
{
    /// <summary>Mapa carregado na cena: grade de colisao e busca de caminho (A*, 8 direcoes).</summary>
    [DefaultExecutionOrder(-100)]
    public class WorldMap : MonoBehaviour
    {
        [SerializeField] private TextAsset mapJson;

        public static WorldMap Current { get; private set; }
        public MapData Data { get; private set; }
        public bool HasMonsters => Data.zones.Length > 0;

        private bool[] blocked, solid; // nao se anda; nem se anda nem se ve atraves
        private float[] cost; private int[] parent, visit; // memoria da busca, reaproveitada: o campo e grande e os monstros recalculam sempre
        private int search;
        private int columns, rows;
        private float cell; // tamanho da celula em unidades do mundo

        private static readonly Vector2[] Clearance = { new Vector2(-0.16f, 0f), new Vector2(0.16f, 0f), new Vector2(0f, -0.13f), new Vector2(0f, 0.13f) };

        public void SetMap(TextAsset json) => mapJson = json;

        private void Awake()
        {
            Current = this;
            Data = MapData.Parse(mapJson);
            rows = Data.collision.Length;
            columns = Data.collision[0].Length;
            cell = (float)Data.collisionCell / Data.tile;
            blocked = new bool[rows * columns];
            solid = new bool[blocked.Length];
            cost = new float[blocked.Length]; parent = new int[blocked.Length]; visit = new int[blocked.Length];
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    blocked[y * columns + x] = Data.collision[y][x] != '0';
                    solid[y * columns + x] = Data.collision[y][x] == '1'; // 2 = agua, cerca: a flecha passa por cima
                }
        }

        private Vector2Int ToCell(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(-p.y / cell));
        private Vector2 ToPoint(int index) => new Vector2((index % columns + 0.5f) * cell, -(index / columns + 0.5f) * cell);
        private bool IsBlocked(int x, int y) => x < 0 || y < 0 || x >= columns || y >= rows || blocked[y * columns + x];
        public bool IsBlocked(Vector2 p) { Vector2Int c = ToCell(p); return IsBlocked(c.x, c.y); }

        /// <summary>Linha de tiro livre entre dois pontos do chao: Bresenham pelas celulas, parando em muro, tronco e pedra alta.</summary>
        public bool Sees(Vector2 from, Vector2 to)
        {
            Vector2Int a = ToCell(from), b = ToCell(to);
            int dx = Mathf.Abs(b.x - a.x), dy = -Mathf.Abs(b.y - a.y), sx = a.x < b.x ? 1 : -1, sy = a.y < b.y ? 1 : -1, error = dx + dy;
            while (true)
            {
                if (a.x < 0 || a.y < 0 || a.x >= columns || a.y >= rows || solid[a.y * columns + a.x]) return false;
                if (a == b) return true;
                int twice = error * 2;
                if (twice >= dy) { error += dy; a.x += sx; }
                if (twice <= dx) { error += dx; a.y += sy; }
            }
        }

        /// <summary>Preenche <paramref name="path"/> com os pontos ate o destino. Destino bloqueado usa a celula livre mais proxima.</summary>
        public bool FindPath(Vector2 from, Vector2 to, List<Vector2> path)
        {
            path.Clear();
            Vector2Int s = ToCell(from), e = ToCell(to);
            bool exact = !IsBlocked(e.x, e.y);
            if (!exact && !NearestFree(ref e)) return false;
            if (s.x < 0 || s.y < 0 || s.x >= columns || s.y >= rows) return false;

            int start = s.y * columns + s.x, goal = e.y * columns + e.x;
            search++;
            var open = new MinHeap();
            cost[start] = 0f; visit[start] = search;
            open.Push(start, 0f);

            while (open.Count > 0)
            {
                int current = open.Pop();
                if (current == goal) break;
                int x = current % columns, y = current / columns;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0 || IsBlocked(x + dx, y + dy)) continue;
                        bool diagonal = dx != 0 && dy != 0;
                        if (diagonal && (IsBlocked(x + dx, y) || IsBlocked(x, y + dy))) continue; // nao corta quinas
                        int next = (y + dy) * columns + x + dx;
                        float g = cost[current] + (diagonal ? 1.41421f : 1f);
                        if (visit[next] == search && g >= cost[next] - 1e-4f) continue;
                        visit[next] = search;
                        cost[next] = g;
                        parent[next] = current;
                        int ax = Mathf.Abs(x + dx - e.x), ay = Mathf.Abs(y + dy - e.y);
                        open.Push(next, g + Mathf.Max(ax, ay) + 0.41421f * Mathf.Min(ax, ay));
                    }
            }
            if (goal != start && visit[goal] != search) return false;

            var raw = new List<Vector2>();
            for (int c = goal; c != start; c = parent[c]) raw.Add(ToPoint(c));
            raw.Reverse();
            if (exact) { if (raw.Count > 0) raw[raw.Count - 1] = to; else raw.Add(to); }

            // remove pontos intermediarios com linha de visao livre
            Vector2 cursor = from;
            for (int i = 0; i < raw.Count;)
            {
                int k = raw.Count - 1;
                while (k > i && !IsClear(cursor, raw[k])) k--;
                path.Add(raw[k]);
                cursor = raw[k];
                i = k + 1;
            }
            return path.Count > 0;
        }

        private bool NearestFree(ref Vector2Int c)
        {
            for (int r = 1; r < 16; r++)
            {
                int best = int.MaxValue;
                Vector2Int found = c;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                        if (dx * dx + dy * dy < best && !IsBlocked(c.x + dx, c.y + dy)) { best = dx * dx + dy * dy; found = new Vector2Int(c.x + dx, c.y + dy); }
                if (best != int.MaxValue) { c = found; return true; }
            }
            return false;
        }

        private bool IsClear(Vector2 a, Vector2 b)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.125f));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, (float)i / steps);
                foreach (Vector2 o in Clearance) if (IsBlocked(p + o)) return false;
            }
            return true;
        }

        private class MinHeap
        {
            private readonly List<KeyValuePair<float, int>> items = new List<KeyValuePair<float, int>>();
            public int Count => items.Count;
            public void Push(int value, float priority)
            {
                items.Add(new KeyValuePair<float, int>(priority, value));
                for (int i = items.Count - 1; i > 0;)
                {
                    int p = (i - 1) / 2;
                    if (items[p].Key <= items[i].Key) break;
                    Swap(i, p); i = p;
                }
            }
            public int Pop()
            {
                int result = items[0].Value, last = items.Count - 1;
                items[0] = items[last];
                items.RemoveAt(last);
                for (int i = 0; ;)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < items.Count && items[l].Key < items[m].Key) m = l;
                    if (r < items.Count && items[r].Key < items[m].Key) m = r;
                    if (m == i) return result;
                    Swap(i, m); i = m;
                }
            }
            private void Swap(int a, int b) { KeyValuePair<float, int> t = items[a]; items[a] = items[b]; items[b] = t; }
        }
    }
}
