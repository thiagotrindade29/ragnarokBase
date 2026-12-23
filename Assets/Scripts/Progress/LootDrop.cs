using System.Collections.Generic;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Item no chao. Um clique leva o jogador ate ele; some depois de um minuto.</summary>
    public class LootDrop : MonoBehaviour
    {
        private const float Lifetime = 60f, Warning = 8f, HopTime = 0.35f, HopHeight = 0.6f;

        /// <summary>Tempo so do jogador, antes que um saqueador possa recolher.</summary>
        public const float HeroFirst = 4f;

        private static readonly List<LootDrop> all = new List<LootDrop>();
        public static IReadOnlyList<LootDrop> All => all;

        public Item Item { get; private set; }
        public Vector2 Position { get; private set; }
        private int id;
        private float age;
        private Vector2 from;
        private SpriteRenderer sprite, halo;

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        /// <summary>Ja ficou tempo suficiente no chao para um saqueador se interessar.</summary>
        public bool Forgotten => age >= HeroFirst;

        /// <summary>Um saqueador guarda o item: some do chao, mas continua existindo.</summary>
        public void Stow() => gameObject.SetActive(false);

        /// <summary>O saqueador caiu: o item volta ao chao, com o tempo contado do inicio.</summary>
        public void Release(Vector2 origin, int order)
        {
            from = origin;
            Position = Around(origin, order, 0.9f);
            age = 0f;
            transform.position = origin;
            sprite.sortingOrder = YSort.OrderFor(Position.y);
            gameObject.SetActive(true);
        }

        private static Vector2 Around(Vector2 origin, int order, float reach)
        {
            float angle = (order * 137.5f + 200f) * Mathf.Deg2Rad;
            Vector2 to = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f) * reach;
            return WorldMap.Current.IsBlocked(to) ? origin : to;
        }

        /// <summary>Espalha os itens em volta do ponto, so em lugares onde o jogador consegue chegar.</summary>
        public static void Scatter(List<Drop> drops, Vector2 origin)
        {
            for (int i = 0; i < drops.Count; i++)
            {
                Vector2 to = Around(origin, i, drops.Count > 1 ? 0.6f : 0.25f);
                Item item = Progress.Data.Tables.Items[drops[i].item];
                var go = new GameObject("Item " + item.name);
                go.transform.position = origin;
                var drop = go.AddComponent<LootDrop>();
                drop.id = drops[i].id; drop.Item = item; drop.from = origin; drop.Position = to;
                drop.sprite = go.AddComponent<SpriteRenderer>();
                drop.sprite.sprite = ItemArt.Current.Icon(item.id);
                drop.sprite.sharedMaterial = ItemArt.Current.material;
                drop.sprite.sortingLayerName = Layers.World;
                drop.sprite.sortingOrder = YSort.OrderFor(to.y);
                drop.halo = new GameObject("Halo").AddComponent<SpriteRenderer>();
                drop.halo.transform.SetParent(go.transform, false);
                drop.halo.sprite = ItemArt.Current.halo;
                drop.halo.sharedMaterial = ItemArt.Current.material;
                drop.halo.sortingLayerName = Layers.Shadows;
                drop.halo.enabled = false;
            }
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / HopTime);
            transform.position = Vector2.Lerp(from, Position, t) + Vector2.up * (HopHeight * 4f * t * (1f - t));
            halo.enabled = t >= 1f;
            halo.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(age * 4f));
            sprite.enabled = age < Lifetime - Warning || Mathf.Repeat(age, 0.4f) < 0.26f;
            if (age < Lifetime) return;
            Progress.Authority.Expire(id);
            Destroy(gameObject);
        }

        /// <summary>Tenta guardar na mochila. Se nao couber, o item continua no chao.</summary>
        public void Take()
        {
            if (gameObject.activeSelf && Progress.PickUp(id, Item)) { gameObject.SetActive(false); Destroy(gameObject); }
        }

        public static LootDrop At(Vector2 p)
        {
            LootDrop best = null;
            foreach (LootDrop l in all)
            {
                Vector2 d = p - l.Position - Vector2.up * 0.25f;
                if (d.sqrMagnitude < 0.42f * 0.42f && (best == null || d.sqrMagnitude < (p - best.Position - Vector2.up * 0.25f).sqrMagnitude)) best = l;
            }
            return best;
        }
    }
}
