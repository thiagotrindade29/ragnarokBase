using System;
using System.Collections.Generic;
using System.Linq;
using Solverde.Rules;
using UnityEngine;
using static Solverde.Paint;

namespace Solverde
{
    /// <summary>
    /// Personagem, mochila, loja e botoes rapidos. Desenha o estado do personagem e transforma cliques em pedidos ao Progress.
    /// Cada desenho registra as areas clicaveis; o clique usa as do ultimo quadro.
    /// </summary>
    public class Windows
    {
        private class Spot { public string id; public Rect rect; public Action act; }

        private const int Columns = 6;
        private static readonly Color Well = new Color32(236, 221, 187, 255), WellEdge = new Color32(190, 163, 128, 255), Glow = new Color32(255, 246, 214, 255);

        private readonly List<Spot> spots = new List<Spot>();
        private readonly List<Rect> frames = new List<Rect>(); // janelas visiveis
        private Rect frame; // a que esta sendo desenhada
        private Vector2 pointer;
        private string selected, discarding; // discarding: item que espera a confirmacao do descarte
        private int zoom; // ampliacao inteira dos icones
        private float slot, pad;

        public bool BagOpen { get; private set; }
        public Shop Shop { get; private set; }
        public bool Shopping => Shop != null;
        public bool CharacterOpen { get; private set; }
        public bool Open => BagOpen || CharacterOpen || Shopping;

        public void ToggleBag() { BagOpen = !BagOpen; selected = discarding = null; }
        public void ToggleCharacter() { CharacterOpen = !CharacterOpen; selected = discarding = null; }
        public void OpenShop(Shop shop) { BagOpen = CharacterOpen = false; Shop = shop; selected = null; }
        public void Close() { BagOpen = CharacterOpen = false; Shop = null; selected = discarding = null; }

        private static Vector2 Flip(Vector2 p) => new Vector2(p.x, Screen.height - p.y);
        /// <summary>O ponto da tela esta sobre a interface?</summary>
        public bool Covers(Vector2 screen) { Vector2 p = Flip(screen); return frames.Any(f => f.Contains(p)) || spots.Any(s => s.rect.Contains(p)); }
        /// <summary>Entrega o clique a interface. Falso = o clique e do mundo.</summary>
        public bool Click(Vector2 screen)
        {
            if (!Covers(screen)) return false;
            Vector2 p = Flip(screen);
            spots.LastOrDefault(s => s.rect.Contains(p))?.act();
            return true;
        }
        /// <summary>Centro de um botao na tela, ou nulo se ele nao esta visivel.</summary>
        public Vector2? Find(string id) { Spot s = spots.Find(q => q.id == id); return s == null ? (Vector2?)null : Flip(s.rect.center); }

        public void Draw(Vector2 screenPointer, bool quickButtons)
        {
            pointer = Flip(screenPointer);
            spots.Clear();
            frames.Clear();
            zoom = Mathf.Max(1, Mathf.RoundToInt(1.7f * K));
            slot = 24f * zoom + 8f * K;
            pad = 14f * K;
            if (quickButtons && !Shopping) Quick();
            if (Shopping) Store();
            else
            {
                if (BagOpen) Bag();
                if (CharacterOpen) Body();
            }
        }

        // ---------- botoes rapidos
        private void Quick()
        {
            float y = Screen.height - slot - 12f * K, x = Screen.width - slot - 12f * K;
            Item potion = Progress.BestPotion();
            var r = new Rect(x, y, slot, slot);
            Cell(r, "quick:potion", potion, potion == null ? 0 : Progress.Hero.Count(potion.id), false, () => Progress.Drink());
            Text(new Rect(r.x + 4f * K, r.y + 1f * K, slot, 14f * K), "Q", 10f, FontStyle.Bold, Accent, TextAnchor.UpperLeft);
            Button(new Rect(x - 92f * K, y + slot - 26f * K, 84f * K, 26f * K), "quick:bag", "Mochila (I)", ToggleBag);
            int points = Progress.Hero.Points;
            float w = (points > 0 ? 136f : 104f) * K;
            Button(new Rect(x - 98f * K - w, y + slot - 26f * K, w, 26f * K), "quick:character", points > 0 ? $"Personagem (C)  +{points}" : "Personagem (C)", ToggleCharacter);
        }

        // ---------- mochila
        private void Bag()
        {
            float w = Columns * slot + 2f * pad, h = 36f * K + slot + 26f * K + 4f * slot + 126f * K;
            Begin(new Rect(Screen.width - w - 12f * K, Mathf.Max(12f * K, (Screen.height - h) / 2f - 10f * K), w, h), "Mochila");
            Button(new Rect(frame.x + pad + 76f * K, frame.y + 9f * K, 72f * K, 19f * K), "do:sort", "Organizar", Progress.SortBag);
            float y = frame.y + 36f * K;
            for (int i = 0; i < ItemKind.Worn.Length; i++) Place(ItemKind.Worn[i], frame.x + pad + i * slot, y);
            Grid(frame.x + pad, y + slot + 22f * K, _ => false, UseOrWear);
            Footer();
        }

        private static readonly Dictionary<string, string> PlaceNames = new Dictionary<string, string>
        {
            { ItemKind.Weapon, "Arma" }, { ItemKind.Shield, "Escudo" }, { ItemKind.Head, "Cabeça" }, { ItemKind.Armor, "Corpo" }, { ItemKind.Boots, "Botas" }, { ItemKind.Charm, "Amuleto" }
        };

        /// <summary>Um lugar do corpo, com a peca vestida.</summary>
        private void Place(string kind, float x, float y)
        {
            string key = "worn:" + kind;
            Item item = Progress.Hero.Worn(kind);
            Cell(new Rect(x, y, slot, slot), key, item, 1, item != null && selected == key, () => Pick(key, () => Progress.TakeOff(kind)));
            Text(new Rect(x, y + slot - 1f * K, slot, 14f * K), PlaceNames[kind], 9f, FontStyle.Bold, Muted, TextAnchor.MiddleCenter);
        }

        // ---------- personagem
        private const int PortraitSize = 64;

        private void Body()
        {
            ICharacterView hero = Progress.Hero;
            float cell = slot + 14f * K, portrait = PortraitSize * zoom, w = 2f * slot + portrait + 2f * pad + 24f * K;
            float h = 36f * K + 3f * cell + 26f * K + hero.Attributes.Count * 21f * K + 8f * K + 4f * 15f * K + 58f * K;
            Begin(new Rect(12f * K, Mathf.Min(132f * K, Screen.height - h - 12f * K), w, h), hero.Class.name);
            float x = frame.x + pad, y = frame.y + 34f * K, inner = w - 2f * pad;
            for (int i = 0; i < 3; i++) { Place(ItemKind.Worn[i], x, y + i * cell); Place(ItemKind.Worn[i + 3], x + inner - slot, y + i * cell); }
            // retrato: o proprio sprite do jogador, ao vivo
            var pic = new Rect(Mathf.Round(frame.center.x - portrait / 2f), Mathf.Round(y + 1.5f * cell - portrait / 2f - 8f * K), portrait, portrait);
            Box(pic, WellEdge, Well, 1f, 5f);
            Icon(pic, PlayerController.Body.GetComponent<SpriteRenderer>().sprite, new Rect(24f, 18f, PortraitSize, PortraitSize));
            Text(new Rect(pic.x, pic.yMax + 2f * K, pic.width, 15f * K), "Nível " + hero.Level, 11f, FontStyle.Bold, Ink, TextAnchor.MiddleCenter);

            y += 3f * cell + 4f * K;
            Text(new Rect(x, y, inner, 18f * K), "Atributos", 11f, FontStyle.Bold, Muted, TextAnchor.MiddleLeft);
            Text(new Rect(x, y, inner, 18f * K), hero.Points == 0 ? "Sem pontos livres" : "Pontos livres: " + hero.Points, 11f, FontStyle.Bold, hero.Points > 0 ? Accent : Muted, TextAnchor.MiddleRight);
            y += 20f * K;
            string hint = "Clique duas vezes em uma peça para retirá-la.";
            Stats next = null;
            foreach (AttributeScore a in hero.Attributes)
            {
                var row = new Rect(x, y, inner, 20f * K);
                int cost = hero.CostOf(a.Def.id);
                var plus = new Rect(row.xMax - 44f * K, row.y + 1f * K, 44f * K, 18f * K);
                Text(row, a.Def.name, 11.5f, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
                Text(new Rect(x + 68f * K, y, 28f * K, row.height), a.Total.ToString(), 12.5f, FontStyle.Bold, Accent, TextAnchor.MiddleRight);
                string parts = a.Base + (a.Spent > 0 ? " +" + a.Spent : "") + (a.Gear > 0 ? " +" + a.Gear + " peças" : "");
                if (a.Extra > 0) Text(new Rect(x + 102f * K, y, 80f * K, row.height), parts, 9.5f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
                if (hero.Points >= cost) Button(plus, "raise:" + a.Def.id, cost == 1 ? "+1" : $"+1 ({cost})", () => Progress.Raise(a.Def.id));
                else if (hero.Points > 0) Text(plus, "custa " + cost, 9.5f, FontStyle.Normal, Muted, TextAnchor.MiddleRight);
                if (row.Contains(pointer)) { hint = a.Def.text; if (hero.Points >= cost && plus.Contains(pointer)) next = hero.PreviewRaise(a.Def.id); }
                y += 21f * K;
            }

            Item item = Shown(out string key);
            if (item != null && key.StartsWith("worn:")) hint = item.name + ":  " + Effects(item);
            else if (item != null && item.Wearable && next == null) next = hero.Preview(item);
            y += 4f * K;
            Numbers(hero.Stats, next, x, y, inner);
            y += 4f * 15f * K + 4f * K;
            Text(new Rect(x, y, inner, 16f * K), hint, 10f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
            Button(new Rect(x, frame.yMax - 32f * K, inner, 22f * K), "do:look", PlayerLook.UseWarrior ? "Voltar ao visual atual" : "Experimentar o visual do Guerreiro", () => PlayerLook.UseWarrior = !PlayerLook.UseWarrior);
        }

        /// <summary>Numeros que a tela mostra e compara, com o sentido em que cada um melhora.</summary>
        private static readonly (string name, Func<Stats, float> of, Func<float, string> show)[] Shows =
        {
            ("Vida", s => s.maxHp, v => v.ToString("0")), ("Ataque", s => s.attack, v => v.ToString("0")), ("Defesa", s => s.defense, v => v.ToString("0")), ("Precisão", s => s.accuracy, v => v.ToString("0")),
            ("Esquiva", s => s.evasion, v => v.ToString("0")), ("Crítico", s => s.critical * 100f, v => v.ToString("0") + "%"), ("Golpes/s", s => 1f / s.interval, v => v.ToString("0.00"))
        };

        /// <summary>Numeros de combate em duas colunas. Com next, mostra em cores como cada um ficaria.</summary>
        private static void Numbers(Stats now, Stats next, float x, float y, float width)
        {
            float half = width / 2f - 7f * K;
            for (int i = 0; i < Shows.Length; i++)
            {
                var r = new Rect(x + i / 4 * (half + 14f * K), y + i % 4 * 15f * K, half, 15f * K);
                float a = Shows[i].of(now), b = next == null ? a : Shows[i].of(next);
                bool changed = Mathf.Abs(b - a) > 0.004f;
                Text(r, Shows[i].name, 10.5f, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
                Text(r, Shows[i].show(b), 10.5f, FontStyle.Bold, !changed ? Ink : b > a ? Better : Accent, TextAnchor.MiddleRight);
            }
        }

        /// <summary>Uma linha: o que muda ao trocar a peca atual por esta.</summary>
        private static void Compare(Item item, float x, float y)
        {
            ICharacterView hero = Progress.Hero;
            Refusal no = hero.CanWear(item);
            Item now = hero.Worn(item.kind);
            void Put(string text, Color color) { Text(new Rect(x, y, 200f * K, 16f * K), text, 10.5f, FontStyle.Bold, color, TextAnchor.MiddleLeft); x += Measure(text, 10.5f, FontStyle.Bold).x + 7f * K; }
            if (no == Refusal.LevelTooLow) { Put("Requer nível " + item.level, Accent); return; }
            if (no != Refusal.None) { Put(Progress.Explain(no), Accent); return; }
            Put(now == null ? "Lugar vazio:" : now == item ? "Igual à que você usa" : "Troca:", Muted);
            if (now == item) return;
            Stats next = hero.Preview(item);
            foreach (var s in Shows)
            {
                float d = s.of(next) - s.of(hero.Stats);
                if (Mathf.Abs(d) > 0.004f) Put(s.name + (d > 0f ? " +" : " -") + s.show(Mathf.Abs(d)), d > 0f ? Better : Accent);
            }
        }

        private void UseOrWear(Item item) { if (item.kind == ItemKind.Potion) Progress.Drink(item); else if (item.Wearable) Progress.Wear(item); }

        private void Footer()
        {
            Item item = Shown(out string key);
            float y = frame.yMax - 108f * K;
            if (item == null) { Text(new Rect(frame.x + pad, y, frame.width, 18f * K), "Clique em um item para ver o que ele faz.", 10.5f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft); return; }
            Describe(item, frame.x + pad, y);
            if (key != selected) return;
            var r = new Rect(frame.xMax - pad - 84f * K, frame.yMax - 34f * K, 84f * K, 24f * K);
            if (key.StartsWith("bag:"))
            {
                int have = Progress.Hero.Count(item.id);
                bool sure = discarding == key, alone = item.kind == ItemKind.Material;
                var d = new Rect(alone ? r.x - 26f * K : r.x - 116f * K, r.y, 110f * K, r.height);
                Button(d, "do:discard", sure ? "Descartar " + have + "?" : "Descartar", () => { if (sure) { Progress.Discard(item, Progress.Hero.Count(item.id)); discarding = null; } else discarding = key; });
            }
            if (key.StartsWith("worn:")) Button(r, "do:off", "Retirar", () => Progress.TakeOff(item.kind));
            else if (item.kind == ItemKind.Potion) Button(r, "do:use", "Usar", () => Progress.Drink(item));
            else if (item.Wearable) Button(r, "do:wear", "Equipar", () => Progress.Wear(item));
        }

        // ---------- loja
        private void Store()
        {
            float list = 236f * K, w = list + Columns * slot + 3f * pad, h = 36f * K + 20f * K + Mathf.Max(4, Shop.sells.Length) * slot + 92f * K;
            Begin(new Rect((Screen.width - w) / 2f, Mathf.Max(12f * K, (Screen.height - h) / 2f), w, h), Shop.npc);
            float x = frame.x + pad, y = frame.y + 36f * K, right = x + list + pad;
            Text(new Rect(x, y, list, 16f * K), Shop.sells.Length > 0 ? "À venda" : "Só compra de você", 10.5f, FontStyle.Bold, Muted, TextAnchor.MiddleLeft);
            Text(new Rect(right, y, list, 16f * K), "Sua mochila", 10.5f, FontStyle.Bold, Muted, TextAnchor.MiddleLeft);
            y += 20f * K;
            for (int i = 0; i < Shop.sells.Length; i++)
            {
                Item item = Progress.Data.Tables.Items[Shop.sells[i]];
                string key = "ware:" + item.id;
                var row = new Rect(x, y + i * slot, list, slot);
                Action act = () => Pick(key, () => Progress.Buy(Shop, item, 1));
                Cell(new Rect(row.x, row.y, slot, slot), key, item, 1, selected == key, act);
                spots.Add(new Spot { id = key, rect = row, act = act });
                Text(new Rect(row.x + slot + 8f * K, row.y + slot / 2f - 17f * K, list, 17f * K), item.name, 11.5f, FontStyle.Bold, selected == key ? Accent : Ink, TextAnchor.MiddleLeft);
                Price(new Vector2(row.x + slot + 8f * K, row.y + slot / 2f + 1f * K), item.price, item.price > Progress.Hero.Gold);
            }
            Grid(right, y, item => !Shop.Wants(item), item => Progress.Sell(Shop, item, 1));
            StoreFooter();
        }

        private void StoreFooter()
        {
            Item item = Shown(out string key);
            float y = frame.yMax - 74f * K, x = frame.x + pad;
            if (item == null) { Text(new Rect(x, y, frame.width, 18f * K), "Clique em um item para comprar ou vender.", 10.5f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft); return; }
            Describe(item, x, y);
            bool ware = key.StartsWith("ware:");
            if (!ware && !Shop.Wants(item)) { Text(new Rect(frame.x, y, frame.width - pad, 18f * K), "Não compra este item", 10.5f, FontStyle.Normal, Muted, TextAnchor.MiddleRight); return; }
            int each = ware ? item.price : Shop.Offer(item), have = Progress.Hero.Count(item.id);
            Text(new Rect(frame.x, y, frame.width - pad, 18f * K), (ware ? "Preço: " : "Paga: ") + each + (ware ? "" : " cada"), 11.5f, FontStyle.Bold, Ink, TextAnchor.MiddleRight);
            if (key != selected) return;
            Rect Slot(int i) => new Rect(frame.xMax - pad - (i + 1) * 104f * K + 4f * K, frame.yMax - 34f * K, 100f * K, 24f * K);
            if (ware)
            {
                Button(Slot(item.Wearable ? 0 : 1), "do:buy", "Comprar 1", () => Progress.Buy(Shop, item, 1));
                if (!item.Wearable) Button(Slot(0), "do:buy5", "Comprar 5", () => Progress.Buy(Shop, item, 5));
                return;
            }
            Button(Slot(have > 1 ? 1 : 0), "do:sell", "Vender 1", () => Progress.Sell(Shop, item, 1));
            if (have > 1) Button(Slot(0), "do:sellall", "Vender " + have, () => Progress.Sell(Shop, item, Progress.Hero.Count(item.id)));
        }

        private static void Price(Vector2 at, int price, bool tooMuch)
        {
            Icon(new Rect(at.x, at.y + 1f * K, 13f * K, 13f * K), ItemArt.Current.coin);
            Text(new Rect(at.x + 17f * K, at.y, 100f * K, 16f * K), price.ToString(), 11f, FontStyle.Bold, tooMuch ? Accent : Ink, TextAnchor.MiddleLeft);
        }

        // ---------- partes comuns
        private void Begin(Rect area, string title)
        {
            frame = area;
            frames.Add(area);
            Panel(area);
            Text(new Rect(frame.x + pad, frame.y + 9f * K, frame.width, 20f * K), title, 14f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Purse(frame.xMax - 44f * K, frame.y + 11f * K);
            Button(new Rect(frame.xMax - 32f * K, frame.y + 8f * K, 22f * K, 20f * K), "close", "X", Close);
        }

        private void Grid(float x, float y, Func<Item, bool> dim, Action<Item> primary)
        {
            IReadOnlyList<Stack> items = Progress.Hero.Items;
            for (int i = 0; i < Rules.Bag.Slots; i++)
            {
                var r = new Rect(x + i % Columns * slot, y + i / Columns * slot, slot, slot);
                if (i >= items.Count) { Cell(r, null, null, 0, false, null); continue; }
                Item item = Progress.Data.Tables.Items[items[i].item];
                string key = "bag:" + item.id;
                Cell(r, key, item, items[i].count, selected == key, () => Pick(key, () => primary(item)), dim(item));
            }
        }

        /// <summary>O primeiro clique seleciona; clicar de novo no mesmo item faz a acao principal.</summary>
        private void Pick(string key, Action again) { discarding = null; if (selected == key) again(); else selected = key; }

        /// <summary>Item em destaque no rodape: o que esta sob o cursor ou, sem nenhum, o selecionado.</summary>
        private Item Shown(out string key)
        {
            key = spots.LastOrDefault(s => s.rect.Contains(pointer) && Resolve(s.id) != null)?.id ?? selected;
            return Resolve(key);
        }

        private static Item Resolve(string key)
        {
            if (key == null) return null;
            string id = key.Substring(key.IndexOf(':') + 1);
            if (key.StartsWith("worn:")) return Progress.Hero.Worn(id);
            if (key.StartsWith("ware:")) return Progress.Data.Tables.Items[id];
            return key.StartsWith("bag:") && Progress.Hero.Count(id) > 0 ? Progress.Data.Tables.Items[id] : null;
        }

        private static void Describe(Item item, float x, float y)
        {
            Text(new Rect(x, y, 300f * K, 18f * K), item.name, 12.5f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Text(new Rect(x, y + 18f * K, 300f * K, 16f * K), item.text, 10.5f, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
            Text(new Rect(x, y + 35f * K, 300f * K, 16f * K), Effects(item), 10.5f, FontStyle.Bold, item.level > Progress.Hero.Level ? Accent : Ink, TextAnchor.MiddleLeft);
            if (item.Wearable) Compare(item, x, y + 51f * K);
        }

        private static string Effects(Item i)
        {
            var parts = new List<string>();
            if (i.heal > 0) parts.Add("Cura " + i.heal);
            if (i.attack > 0) parts.Add("Ataque +" + i.attack);
            if (i.defense > 0) parts.Add("Defesa +" + i.defense);
            if (i.maxHp > 0) parts.Add("Vida +" + i.maxHp);
            if (i.evasion > 0) parts.Add("Esquiva +" + i.evasion);
            if (i.critical > 0f) parts.Add("Crítico +" + Mathf.RoundToInt(i.critical * 100f) + "%");
            foreach (AttributeValue a in i.attributes ?? Array.Empty<AttributeValue>()) parts.Add(Progress.Data.Tables.Attributes.First(d => d.id == a.id).name + " +" + a.value);
            if (i.level > 1) parts.Add("Nível " + i.level);
            return string.Join("  ", parts);
        }

        private void Cell(Rect r, string id, Item item, int count, bool chosen, Action act, bool faded = false)
        {
            float g = 2f * K;
            r = new Rect(r.x + g / 2f, r.y + g / 2f, r.width - g, r.height - g);
            bool hover = act != null && item != null && r.Contains(pointer);
            Box(r, chosen ? Accent : WellEdge, hover ? Glow : Well, chosen ? 2f : 1f, 4f);
            if (item == null) return;
            float size = 24f * zoom;
            var icon = new Rect(Mathf.Round(r.center.x - size / 2f), Mathf.Round(r.center.y - size / 2f), size, size);
            Icon(icon, ItemArt.Current.Icon(item.id), faded ? 0.3f : 1f);
            if (count > 1) Outlined(new Vector2(r.xMax - 12f * K, r.yMax - 16f * K), count.ToString(), 10f, Color.white, TextAnchor.UpperCenter);
            if (act != null) spots.Add(new Spot { id = id, rect = r, act = act });
        }

        private void Button(Rect r, string id, string text, Action act)
        {
            Box(r, Border, r.Contains(pointer) ? Glow : Paper, 1.5f, 4f);
            Text(r, text, 10.5f, FontStyle.Bold, Accent, TextAnchor.MiddleCenter);
            spots.Add(new Spot { id = id, rect = r, act = act });
        }
    }
}
