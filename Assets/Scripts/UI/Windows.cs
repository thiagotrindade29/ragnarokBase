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
        private class Spot
        {
            public string id; public Rect rect; public Action act;
            /// <summary>Habilidade que se pode arrastar daqui, e atalho da barra (-1 = nao e um).</summary>
            public string skill; public int bar = -1;
        }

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
        public Proposal Offer { get; private set; }
        /// <summary>Loja ou proposta aberta: o clique nao chega ao mundo.</summary>
        public bool Modal => Shopping || Offer != null;
        /// <summary>A loja mostra a bancada de refino, ou a de fabricar, em vez dos produtos.</summary>
        public bool Forging { get; private set; }
        public bool Crafting { get; private set; }
        /// <summary>A loja mostra o bau do jogador.</summary>
        public bool Keeping { get; private set; }
        private float forgedAt = -9f; // hora da ultima tentativa, para o brilho do resultado
        private bool forgedWell;
        public bool CharacterOpen { get; private set; }
        public bool SkillsOpen { get; private set; }
        public bool Open => BagOpen || CharacterOpen || SkillsOpen || Modal;

        public void ToggleBag() { BagOpen = !BagOpen; selected = discarding = null; }
        public void ToggleCharacter() { CharacterOpen = !CharacterOpen; SkillsOpen = false; selected = discarding = null; }
        /// <summary>Ocupa o mesmo canto da janela do personagem: abrir uma fecha a outra.</summary>
        public void ToggleSkills() { SkillsOpen = !SkillsOpen; CharacterOpen = false; selected = discarding = null; }
        public void OpenShop(Shop shop) { BagOpen = CharacterOpen = SkillsOpen = Forging = Crafting = Keeping = false; Shop = shop; selected = discarding = null; }
        public void Propose(Proposal offer) { Close(); Offer = offer; }
        public void ToggleForge() { Forging = !Forging; Crafting = false; selected = discarding = null; forgedAt = -9f; }
        public void ToggleCraft() { Crafting = !Crafting; Forging = false; selected = discarding = null; forgedAt = -9f; }
        public void ToggleChest() { Keeping = !Keeping; Forging = Crafting = false; selected = discarding = null; }
        public void Close() { BagOpen = CharacterOpen = SkillsOpen = Forging = Crafting = Keeping = false; Shop = null; Offer = null; selected = discarding = null; held = null; }

        private static Vector2 Flip(Vector2 p) => new Vector2(p.x, Screen.height - p.y);
        /// <summary>O ponto da tela esta sobre a interface?</summary>
        public bool Covers(Vector2 screen) { Vector2 p = Flip(screen); return frames.Any(f => f.Contains(p)) || spots.Any(s => s.rect.Contains(p)); }
        /// <summary>Entrega o clique a interface. Falso = o clique e do mundo.</summary>
        public bool Click(Vector2 screen)
        {
            if (!Covers(screen)) return false;
            Vector2 p = Flip(screen);
            Spot s = spots.LastOrDefault(q => q.rect.Contains(p));
            if (s?.skill != null) { held = s; heldAt = p; } // so se sabe se e clique ou arrasto ao soltar
            else s?.act?.Invoke();
            return true;
        }

        private Spot held; // habilidade presa ao cursor
        private Vector2 heldAt;
        private bool Dragging => held != null && Vector2.Distance(pointer, heldAt) > 6f * K;

        /// <summary>Acompanha o botao do mouse. Ao soltar: no mesmo lugar e um clique; num atalho, poe a habilidade; fora da interface, tira da barra.</summary>
        public void Hold(Vector2 screen, bool down)
        {
            if (held == null || down) return;
            Spot from = held;
            held = null;
            Vector2 p = Flip(screen);
            if (!new Rect(0f, 0f, Screen.width, Screen.height).Contains(p)) return;
            Spot to = spots.LastOrDefault(q => q.rect.Contains(p));
            if (to != null && to.id == from.id) to.act?.Invoke();
            else if (to != null && to.bar >= 0) Progress.Arrange(to.bar, from.skill);
            else if (from.bar >= 0 && !Covers(screen)) Progress.Arrange(from.bar, "");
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
            if (!SkillsOpen) draft.Clear(); // fechar a janela sem aplicar desiste do rascunho
            if (quickButtons && !Modal) { Quick(); SkillBar(); }
            if (Offer != null) Deal();
            else if (Shopping) Store();
            else
            {
                if (BagOpen) Bag();
                if (CharacterOpen) Body();
                if (SkillsOpen) Skills();
            }
            if (Dragging) { float size = 24f * zoom; Icon(new Rect(Mathf.Round(pointer.x - size / 2f), Mathf.Round(pointer.y - size / 2f), size, size), SkillArt.Current.Icon(held.skill), 0.85f); }
        }

        // ---------- botoes rapidos
        private void Quick()
        {
            float y = Screen.height - slot - 12f * K, x = Screen.width - slot - 12f * K;
            Item potion = Progress.BestPotion();
            var r = new Rect(x, y, slot, slot);
            Cell(r, "quick:potion", potion, potion == null ? 0 : Progress.Hero.Count(potion.id), false, () => Progress.Drink());
            Text(new Rect(r.x + 4f * K, r.y + 1f * K, slot, 14f * K), "Q", 10f, FontStyle.Bold, Accent, TextAnchor.UpperLeft);
            float right = Screen.width - 12f * K, top = y - 32f * K;
            void Next(float width, string id, string label, Action act) { right -= width * K; Button(new Rect(right, top, width * K, 26f * K), id, label, act); right -= 6f * K; }
            Next(84f, "quick:bag", "Mochila (I)", ToggleBag);
            int points = Progress.Hero.Points, lessons = Progress.Hero.Lineage.Sum(Progress.Hero.SkillPointsIn);
            Next(points > 0 ? 136f : 104f, "quick:character", points > 0 ? $"Personagem (C)  +{points}" : "Personagem (C)", ToggleCharacter);
            Next(lessons > 0 ? 136f : 104f, "quick:skills", lessons > 0 ? $"Habilidades (K)  +{lessons}" : "Habilidades (K)", ToggleSkills);
            if (Progress.Hero.Stats.rest > 0f) Next(76f, "quick:sit", PlayerController.Body.Fighter.Seated ? "Levantar (X)" : "Sentar (X)", () => PlayerController.Body.GetComponent<PlayerController>().ToggleSit());
        }

        // ---------- habilidades
        /// <summary>Os oito atalhos, ao lado da pocao. O centro da base fica livre: ali esta a saida sul da cidade.</summary>
        private void SkillBar()
        {
            ICharacterView hero = Progress.Hero;
            Fighter body = PlayerController.Body.Fighter;
            int slots = hero.Bar.Count;
            float x = Screen.width - (slots + 1) * slot - 20f * K, y = Screen.height - slot - 12f * K;
            for (int i = 0; i < slots; i++)
            {
                SkillDef s = Progress.InBar(i);
                var place = new Rect(x + i * slot, y, slot, slot);
                if (s == null)
                {
                    Rect empty = Frame(place, null, null, Dragging && place.Contains(pointer));
                    spots.Add(new Spot { id = "bar:" + i, rect = empty, bar = i });
                    Text(new Rect(empty.x + 3f * K, empty.y, slot, 14f * K), (i + 1).ToString(), 10f, FontStyle.Bold, Muted, TextAnchor.UpperLeft);
                    continue;
                }
                SkillRank rank = hero.Skills.Current(s);
                bool usable = hero.CanUse(s) == Refusal.None;
                Rect r = Frame(place, null, null, body.Effects.Any(e => e.Id == s.id) || Dragging && place.Contains(pointer));
                spots.Add(new Spot { id = "bar:" + i, rect = r, bar = i, skill = s.id, act = () => PlayerController.Body.GetComponent<PlayerController>().Use(s) });
                Picture(r, s, !usable ? 0.28f : body.Energy < rank.energy ? 0.5f : 1f);
                float rest = usable ? body.Resting(s.id) : 0f;
                if (rest > 0f)
                {
                    float part = Mathf.Clamp01(rest / rank.cooldown);
                    GUI.DrawTexture(new Rect(r.x, r.y + r.height * (1f - part), r.width, r.height * part), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.14f, 0.1f, 0.2f, 0.62f), 0f, 4f * K);
                    Outlined(new Vector2(r.center.x, r.center.y - 10f * K), Mathf.CeilToInt(rest).ToString(), 14f, Color.white, TextAnchor.UpperCenter);
                }
                Text(new Rect(r.x + 3f * K, r.y, slot, 14f * K), (i + 1).ToString(), 10f, FontStyle.Bold, Accent, TextAnchor.UpperLeft);
                if (rank != null) Text(new Rect(r.x, r.yMax - 14f * K, r.width - 3f * K, 14f * K), rank.energy.ToString(), 9f, FontStyle.Bold, body.Energy < rank.energy ? Accent : EnergyInk, TextAnchor.LowerRight);
                if (r.Contains(pointer) && !Dragging) Tip(s, r);
            }
        }

        private static readonly Color EnergyInk = new Color32(42, 75, 180, 255);

        private void Tip(SkillDef s, Rect over)
        {
            SkillRank rank = Progress.Hero.Skills.Current(s);
            string[] lines = { s.name + (rank == null ? "" : "  " + Progress.Hero.Skills.RankOf(s.id)), rank == null ? "Ainda não aprendida (K)" : Effects(s, rank) };
            float w = Mathf.Max(Measure(lines[0], 11.5f, FontStyle.Bold).x, Measure(lines[1], 10.5f, FontStyle.Normal).x) + 20f * K;
            var r = new Rect(Mathf.Min(over.center.x - w / 2f, Screen.width - w - 12f * K), over.y - 80f * K, w, 42f * K);
            Panel(r);
            Text(new Rect(r.x, r.y + 5f * K, w, 16f * K), lines[0], 11.5f, FontStyle.Bold, Accent, TextAnchor.MiddleCenter);
            Text(new Rect(r.x, r.y + 21f * K, w, 16f * K), lines[1], 10.5f, FontStyle.Normal, Ink, TextAnchor.MiddleCenter);
        }

        private const int SkillRows = 5; // por coluna
        private string page; // classe mostrada na janela de habilidades
        private readonly List<string> draft = new List<string>(); // graus escolhidos e ainda nao aplicados, na ordem

        private void Unpick(string skill)
        {
            var rest = new List<string>(draft);
            rest.RemoveAt(rest.LastIndexOf(skill));
            if (Progress.Hero.CanLearn(rest.ToArray()) == Refusal.None) draft.RemoveAt(draft.LastIndexOf(skill));
            else Progress.Notices.Enqueue("Outra habilidade escolhida depende desse grau.");
        }

        private void Skills()
        {
            ICharacterView hero = Progress.Hero;
            ClassDef shown = hero.Lineage.FirstOrDefault(c => c.id == page) ?? hero.Class;
            if (hero.CanLearn(draft.ToArray()) != Refusal.None) draft.Clear(); // o personagem mudou com a janela aberta
            int Free(ClassDef c) => hero.SkillPointsIn(c) - draft.Count(c.skills.Contains);
            SkillDef[] list = shown.skills.Select(id => Progress.Data.Tables.Skills[id]).ToArray();
            int columns = Mathf.CeilToInt(list.Length / (float)SkillRows), points = Free(shown);
            float row = Mathf.Max(slot, 62f * K) + 8f * K, inner = 380f * K, w = columns * inner + (columns + 1) * pad;
            float h = 66f * K + Mathf.Min(SkillRows, list.Length) * row + 38f * K;
            Begin(new Rect(12f * K, Mathf.Min(PanelTop * K, Screen.height - h - 12f * K), w, h), "Habilidades");
            float x = frame.x + pad, y = frame.y + 36f * K, tab = x;
            if (hero.Lineage.Count > 1)
                foreach (ClassDef c in hero.Lineage)
                {
                    string label = c.name + (Free(c) > 0 ? "  +" + Free(c) : "");
                    var t = new Rect(tab, y, Measure(label, 10.5f, FontStyle.Bold).x + 18f * K, 20f * K);
                    if (c == shown) { Box(t, Accent, Glow, 2f, 4f); Text(t, label, 10.5f, FontStyle.Bold, Accent, TextAnchor.MiddleCenter); }
                    else Button(t, "page:" + c.id, label, () => page = c.id);
                    tab = t.xMax + 6f * K;
                }
            Text(new Rect(tab + 4f * K, y, inner, 20f * K), points > 0 ? "Pontos livres: " + points : shown == hero.Class && !hero.AtMaxClassLevel ? "Um ponto novo a cada nível de classe" : "", 11f, FontStyle.Bold, points > 0 ? Accent : Muted, TextAnchor.MiddleLeft);
            y += 28f * K;
            float top = y, right = x + inner;
            for (int i = 0; i < list.Length; i++)
            {
                SkillDef s = list[i];
                if (i > 0 && i % SkillRows == 0) { x += inner + pad; right = x + inner; y = top; }
                int known = hero.Skills.RankOf(s.id), now = known + draft.Count(id => id == s.id);
                Refusal no = hero.CanLearn(draft.Append(s.id).ToArray());
                var r = new Rect(x, y, slot, slot);
                bool grab = known > 0 && s.Active;
                Rect cell = Frame(r, null, null, false);
                if (grab) { if (cell.Contains(pointer)) Box(cell, WellEdge, Glow, 1f, 4f); spots.Add(new Spot { id = "drag:" + s.id, rect = cell, skill = s.id }); }
                Picture(cell, s, now > 0 ? 1f : 0.35f);
                float left = x + slot + 9f * K, wide = inner - slot - 9f * K;
                Text(new Rect(left, y, wide, 16f * K), s.name, 12f, FontStyle.Bold, now > 0 ? Accent : Ink, TextAnchor.MiddleLeft);
                Text(new Rect(left + Measure(s.name, 12f, FontStyle.Bold).x + 8f * K, y, 60f * K, 16f * K), now + " / " + s.ranks.Length, 10.5f, FontStyle.Bold, now > known ? Better : Muted, TextAnchor.MiddleLeft);
                Text(new Rect(left, y + 16f * K, wide, 15f * K), s.text, 10f, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
                Text(new Rect(left, y + 31f * K, wide, 15f * K), Effects(s, s.ranks[Math.Max(0, now - 1)]), 10f, FontStyle.Bold, now > 0 ? Ink : Muted, TextAnchor.MiddleLeft);
                if (now > 0 && now < s.ranks.Length) Text(new Rect(left, y + 46f * K, wide, 15f * K), "Próximo:  " + Effects(s, s.ranks[now]), 9.5f, FontStyle.Normal, Better, TextAnchor.MiddleLeft);
                else if (now == 0) Text(new Rect(left, y + 46f * K, wide, 15f * K), Needs(s), 9.5f, FontStyle.Normal, no == Refusal.LevelTooLow || no == Refusal.NeedsSkill ? Accent : Muted, TextAnchor.MiddleLeft);
                if (no == Refusal.None) Button(new Rect(right - 24f * K, y - 1f * K, 24f * K, 17f * K), "learn:" + s.id, "+", () => draft.Add(s.id));
                if (now > known) Button(new Rect(right - 52f * K, y - 1f * K, 24f * K, 17f * K), "unlearn:" + s.id, "-", () => Unpick(s.id));
                y += row;
            }
            y = frame.yMax - 32f * K;
            Text(new Rect(frame.x + pad, y, w, 22f * K), draft.Count > 0 ? "Escolhas ainda não aplicadas." : "Arraste um ícone aprendido para a barra (1 a 8).", 10f, FontStyle.Normal, draft.Count > 0 ? Better : Muted, TextAnchor.MiddleLeft);
            if (draft.Count == 0) return;
            Button(new Rect(frame.xMax - pad - 84f * K, y, 84f * K, 22f * K), "do:apply", "Aplicar (" + draft.Count + ")", () => { if (Progress.Learn(draft.ToArray())) draft.Clear(); });
            Button(new Rect(frame.xMax - pad - 160f * K, y, 70f * K, 22f * K), "do:reset", "Desfazer", draft.Clear);
        }

        private static string Needs(SkillDef s)
        {
            if (s.Gift) return "Ajude a " + s.favor.npc + " para aprender. Não gasta pontos.";
            string text = "Requer nível de classe " + s.level;
            if (!string.IsNullOrEmpty(s.needs)) text += $" e {Progress.Data.Tables.Skills[s.needs].name} no grau {s.needsRank}";
            return text + (string.IsNullOrEmpty(s.wears) ? "" : ".  Usa escudo") + (s.weapon == "arco" ? ".  Usa arco" : "");
        }

        private static string Effects(SkillDef s, SkillRank r)
        {
            string Part(float v) => Mathf.RoundToInt(v * 100f) + "%";
            var parts = new List<string>();
            if (r.power > 0f) parts.Add("Dano " + (r.shots > 1 ? r.shots + " x " : "") + Part(r.power));
            if (r.range > 0f) parts.Add("Alcance +" + r.range.ToString("0.#"));
            if (r.accuracy > 0) parts.Add("Precisão +" + r.accuracy);
            if (r.haste > 0f) parts.Add("Rapidez +" + Part(r.haste));
            foreach (AttributeValue a in r.attributes ?? Array.Empty<AttributeValue>()) parts.Add(Progress.Data.Tables.Attributes.First(d => d.id == a.id).name + " +" + a.value);
            if (s.makes != null && s.makes.Any) parts.Add(string.Join(" + ", s.makes.needs.Select(n => n.count + " " + Progress.Data.Tables.Items[n.item].name)) + " = " + s.makes.count + " flechas");
            if (r.aim > 0f) parts.Add("Mira +" + Part(r.aim));
            if (r.reveal > 0f) parts.Add("Revela a " + r.reveal.ToString("0.#") + " tiles");
            if (r.stun > 0f) parts.Add("Atordoa " + Part(r.stun));
            if (r.attack > 0) parts.Add("Ataque +" + r.attack);
            if (r.heal > 0) parts.Add("Cura " + r.heal);
            if (r.sunder > 0f) parts.Add("Defesa -" + Part(r.sunder));
            if (r.rage > 0f) parts.Add("Ataque dele +" + Part(r.rage));
            if (r.ward > 0f) parts.Add("Magia -" + Part(r.ward));
            if (r.hits > 0) parts.Add("Até " + r.hits + " golpes");
            if (r.rest > 0f) parts.Add("Sentado, descansa x" + r.rest.ToString("0.##"));
            if (r.stride > 0f) parts.Add("Pulso ao andar: " + Part(r.stride));
            if (r.pulse > 0) parts.Add($"+{r.pulse + Mathf.RoundToInt(Progress.Hero.Stats.maxHp * r.pulsePart)} a cada {CombatRules.PulseSeconds:0} s");
            if (r.guard > 0f) parts.Add("Recebe -" + Part(r.guard));
            if (r.weaken > 0f) parts.Add("Inimigos causam -" + Part(r.weaken));
            if (r.regen > 0f) parts.Add("Descanso +" + (r.regen * 100f).ToString("0.0") + "%/s");
            if (r.energyRegen > 0f) parts.Add("Energia +" + r.energyRegen.ToString("0.00") + "/s");
            if (r.seconds > 0f) parts.Add(r.seconds.ToString("0.#") + " s");
            if (r.arrows > 0) parts.Add(r.arrows == 1 ? "1 flecha" : r.arrows + " flechas");
            if (r.energy > 0) parts.Add("Energia " + r.energy);
            if (r.cooldown > 0f) parts.Add("Recarga " + r.cooldown.ToString("0.#") + " s");
            return string.Join("  ", parts);
        }

        /// <summary>Moldura de um quadrado; com act, vira clicavel.</summary>
        private Rect Frame(Rect r, string id, Action act, bool lit)
        {
            float g = 2f * K;
            r = new Rect(r.x + g / 2f, r.y + g / 2f, r.width - g, r.height - g);
            Box(r, lit ? Accent : WellEdge, act != null && r.Contains(pointer) ? Glow : Well, lit ? 2f : 1f, 4f);
            if (act != null) spots.Add(new Spot { id = id, rect = r, act = act });
            return r;
        }

        private void Picture(Rect r, SkillDef s, float alpha)
        {
            float size = 24f * zoom;
            Icon(new Rect(Mathf.Round(r.center.x - size / 2f), Mathf.Round(r.center.y - size / 2f), size, size), SkillArt.Current.Icon(s.id), alpha);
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
            { ItemKind.Weapon, "Arma" }, { ItemKind.Shield, "Escudo" }, { ItemKind.Head, "Cabeça" }, { ItemKind.Armor, "Corpo" }, { ItemKind.Boots, "Botas" }, { ItemKind.Charm, "Amuleto" }, { ItemKind.Ammo, "Flechas" }
        };

        /// <summary>Um lugar do corpo, com a peca vestida.</summary>
        private void Place(string kind, float x, float y)
        {
            string key = "worn:" + kind;
            Item item = Progress.Hero.Worn(kind);
            bool ammo = kind == ItemKind.Ammo; // as flechas ficam na mochila: aqui so se ve qual esta em uso
            Cell(new Rect(x, y, slot, slot), key, item, ammo && item != null ? Progress.Hero.Count(item.id) : 1, item != null && selected == key, () => Pick(key, () => { if (!ammo) Progress.TakeOff(kind); }));
            Text(new Rect(x, y + slot - 1f * K, slot, 14f * K), PlaceNames[kind], 9f, FontStyle.Bold, Muted, TextAnchor.MiddleCenter);
        }

        // ---------- personagem
        private const int PortraitSize = 80;
        private const float PanelTop = 168f; // logo abaixo da vida, energia e experiencia

        private void Body()
        {
            ICharacterView hero = Progress.Hero;
            bool quiver = hero.Class.gear.Contains("flecha");
            float cell = slot + 14f * K, rows = quiver ? 4f : 3f, portrait = PortraitSize * zoom, w = 2f * slot + portrait + 2f * pad + 24f * K;
            float h = 36f * K + rows * cell + 26f * K + hero.Attributes.Count * 21f * K + 8f * K + 4f * 15f * K + 32f * K;
            Begin(new Rect(12f * K, Mathf.Min(PanelTop * K, Screen.height - h - 12f * K), w, h), hero.Class.name + "  " + hero.ClassLevel);
            float x = frame.x + pad, y = frame.y + 34f * K, inner = w - 2f * pad;
            for (int i = 0; i < 3; i++) { Place(ItemKind.Worn[i], x, y + i * cell); Place(ItemKind.Worn[i + 3], x + inner - slot, y + i * cell); }
            if (quiver) Quiver(x, y + 3f * cell, inner);
            // retrato: o proprio sprite do jogador, ao vivo
            var pic = new Rect(Mathf.Round(frame.center.x - portrait / 2f), Mathf.Round(y + 1.5f * cell - portrait / 2f - 8f * K), portrait, portrait);
            Box(pic, WellEdge, Well, 1f, 5f);
            Icon(pic, PlayerController.Body.GetComponent<SpriteRenderer>().sprite, new Rect(30f, 23f, PortraitSize, PortraitSize));
            Text(new Rect(pic.x, pic.yMax + 2f * K, pic.width, 15f * K), "Nível " + hero.Level, 11f, FontStyle.Bold, Ink, TextAnchor.MiddleCenter);

            y += rows * cell + 4f * K;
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
                string parts = a.Base + (a.Mastery + a.Skill > 0 ? " +" + (a.Mastery + a.Skill) + " classe" : "") + (a.Spent > 0 ? " +" + a.Spent : "") + (a.Gear > 0 ? " +" + a.Gear + " peças" : "");
                if (a.Extra > 0) Text(new Rect(x + 102f * K, y, 80f * K, row.height), parts, 9.5f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
                if (hero.Points >= cost) Button(plus, "raise:" + a.Def.id, cost == 1 ? "+1" : $"+1 ({cost})", () => Progress.Raise(a.Def.id));
                else if (hero.Points > 0) Text(plus, "custa " + cost, 9.5f, FontStyle.Normal, Muted, TextAnchor.MiddleRight);
                if (row.Contains(pointer)) { hint = a.Def.text; if (hero.Points >= cost && plus.Contains(pointer)) next = hero.PreviewRaise(a.Def.id); }
                y += 21f * K;
            }

            Item item = Shown(out string key);
            if (item != null && key.StartsWith("worn:")) hint = item.name + ":  " + Effects(item);
            else if (item != null && (item.Wearable || item.kind == ItemKind.Ammo && hero.Archery) && next == null) next = hero.Preview(item);
            y += 4f * K;
            Numbers(hero.Stats, next, x, y, inner);
            y += 4f * 15f * K + 4f * K;
            Text(new Rect(x, y, inner, 16f * K), hint, 10f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
        }

        /// <summary>Lugar das flechas: a que esta em uso e, ao lado, as outras da mochila para trocar com um clique.</summary>
        private void Quiver(float x, float y, float inner)
        {
            ICharacterView hero = Progress.Hero;
            Place(ItemKind.Ammo, x, y);
            Item now = hero.Arrow;
            Item[] others = hero.Items.Select(s => Progress.Data.Tables.Items[s.item]).Where(i => i.kind == ItemKind.Ammo && i != now).ToArray();
            if (now == null || others.Length == 0)
            {
                string text = !hero.Archery ? "Equipe um arco para usá-las." : now == null ? "Sem flechas! Tarin vende." : now.name + "   Alcance " + hero.Stats.range.ToString("0.#");
                Text(new Rect(x + slot + 8f * K, y, inner, slot), text, 10.5f, FontStyle.Bold, hero.Archery && now == null ? Accent : Muted, TextAnchor.MiddleLeft);
                return;
            }
            for (int i = 0; i < others.Length; i++)
            {
                Item other = others[i];
                Cell(new Rect(x + inner - (others.Length - i) * slot, y, slot, slot), "bag:" + other.id, other, hero.Count(other.id), false, () => Progress.Wear(other));
            }
        }

        /// <summary>Numeros que a tela mostra e compara, com o sentido em que cada um melhora.</summary>
        private static readonly (string name, Func<Stats, float> of, Func<float, string> show)[] Shows =
        {
            ("Vida", s => s.maxHp, v => v.ToString("0")), ("Ataque", s => s.attack, v => v.ToString("0")), ("Defesa", s => s.defense, v => v.ToString("0")), ("Precisão", s => s.accuracy, v => v.ToString("0")),
            ("Esquiva", s => s.evasion, v => v.ToString("0")), ("Crítico", s => s.critical * 100f, v => v.ToString("0") + "%"), ("Golpes/s", s => 1f / s.interval, v => v.ToString("0.00")), ("Energia", s => s.maxEnergy, v => v.ToString("0"))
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

        private void UseOrWear(Item item) { if (item.kind == ItemKind.Potion) Progress.Drink(item); else if (item.Wearable || item.kind == ItemKind.Ammo) Progress.Wear(item); }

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
            else if (item.Wearable || item.kind == ItemKind.Ammo && Progress.Hero.Worn(ItemKind.Ammo) != item) Button(r, "do:wear", item.Wearable ? "Equipar" : "Usar no arco", () => Progress.Wear(item));
        }

        // ---------- propostas
        private void Deal()
        {
            Proposal o = Offer;
            float w = Mathf.Max(400f * K, o.Text.Max(t => Measure(t, 11f, FontStyle.Bold).x) + 2f * pad + (o.Skill != null ? 24f * zoom + 8f * K : 0f)), h = ((o.Needs != null ? 176f : 140f) + 18f * Mathf.Max(0, o.Text.Length - 3)) * K;
            Begin(new Rect((Screen.width - w) / 2f, Screen.height * 0.3f, w, h), o.Title);
            float x = frame.x + pad, y = frame.y + 38f * K, size = 24f * zoom;
            if (o.Skill != null) { Icon(new Rect(Mathf.Round(x), Mathf.Round(y - 2f * K), size, size), SkillArt.Current.Icon(o.Skill)); x += size + 8f * K; }
            for (int i = 0; i < o.Text.Length; i++) Text(new Rect(x, y + i * 18f * K, w, 16f * K), o.Text[i], 11f, i == 0 ? FontStyle.Bold : FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
            x = frame.x + pad;
            y = frame.yMax - 34f * K;
            foreach (Stack n in o.Needs ?? Array.Empty<Stack>())
            {
                int have = Progress.Hero.Count(n.item);
                Icon(new Rect(Mathf.Round(x), Mathf.Round(y - size - 6f * K), size, size), ItemArt.Current.Icon(n.item));
                string text = $"{Progress.Data.Tables.Items[n.item].name}  {have} / {n.count}";
                Text(new Rect(x + size + 5f * K, y - size - 6f * K, w, size), text, 10.5f, FontStyle.Bold, have < n.count ? Accent : Better, TextAnchor.MiddleLeft);
                x += size + 16f * K + Measure(text, 10.5f, FontStyle.Bold).x;
            }
            Refusal no = o.Allowed();
            if (no == Refusal.None) Button(new Rect(frame.xMax - pad - 100f * K, y, 100f * K, 24f * K), "do:accept", o.Button, () => { Close(); o.Accept(); });
            else Text(new Rect(frame.x, y, w - pad, 24f * K), Progress.Explain(no), 10.5f, FontStyle.Bold, Accent, TextAnchor.MiddleRight);
        }

        // ---------- loja
        private void Store()
        {
            float list = 236f * K, w = list + Columns * slot + 3f * pad, h = 36f * K + 20f * K + Mathf.Max(4, Shop.sells.Length) * slot + 92f * K;
            float top = Mathf.Max(12f * K, (Screen.height - h) / 2f);
            // a bancada comeca no mesmo lugar da loja, para o botao de trocar nao sair debaixo do cursor
            if (Crafting) h = 76f * K + Progress.Data.Tables.Crafting.recipes.Length * (slot + 10f * K);
            if (Forging) h = 122f * K + (1 + Mathf.Max(3, Mathf.CeilToInt(Refinable().Length / (float)ForgeColumns))) * slot;
            if (Keeping) { w = 2f * Columns * slot + 3f * pad; h = 36f * K + 20f * K + ChestRows * slot + 92f * K; }
            Begin(new Rect((Screen.width - w) / 2f, top, w, h), Shop.npc);
            if (Shop.storage) Button(new Rect(frame.xMax - 226f * K, frame.y + 8f * K, 100f * K, 20f * K), "do:chest", Keeping ? "Ver a loja" : "Abrir o baú", ToggleChest);
            if (Keeping) { Chest(frame.x + pad, frame.y + 36f * K); return; }
            if (Shop.npc == Progress.Data.Tables.Refining.npc) Button(new Rect(frame.xMax - 226f * K, frame.y + 8f * K, 100f * K, 20f * K), "do:forge", Forging ? "Ver a loja" : "Refinar peças", ToggleForge);
            if (Shop.npc == Progress.Data.Tables.Crafting.npc) Button(new Rect(frame.xMax - 332f * K, frame.y + 8f * K, 100f * K, 20f * K), "do:craft", Crafting ? "Ver a loja" : "Fabricar", ToggleCraft);
            float x = frame.x + pad, y = frame.y + 36f * K, right = x + list + pad;
            if (Crafting) { Workshop(x, y); return; }
            if (Forging) { Forge(x, y, list, right); return; }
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
            Grid(right, y, item => !Shop.Wants(item), item => SellOne("bag:" + item.id, item));
            StoreFooter();
        }

        // ---------- bau
        private const int ChestRows = 6;

        /// <summary>De um lado o bau, do outro a mochila. Clicar de novo no item escolhido passa a pilha inteira.</summary>
        private void Chest(float x, float y)
        {
            float right = x + Columns * slot + pad, row = frame.yMax - 74f * K;
            Text(new Rect(x, y, 200f * K, 16f * K), $"Baú  {Progress.Hero.Stored.Count} / {Rules.Bag.ChestSlots}", 10.5f, FontStyle.Bold, Muted, TextAnchor.MiddleLeft);
            Text(new Rect(right, y, 200f * K, 16f * K), "Sua mochila", 10.5f, FontStyle.Bold, Muted, TextAnchor.MiddleLeft);
            Grid(x, y + 20f * K, Progress.Hero.Stored, Rules.Bag.ChestSlots, "chest:", item => false, item => Progress.Retrieve(Shop, item, Held(true, item)));
            Grid(right, y + 20f * K, item => false, item => Progress.Store(Shop, item, Held(false, item)));
            Item shown = Shown(out string key);
            if (shown == null) { Text(new Rect(x, row, frame.width, 18f * K), "Clique em um item para guardar ou retirar. O baú é o mesmo em todo lugar.", 10.5f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft); return; }
            Describe(shown, x, row);
            if (key != selected) return;
            bool stored = key.StartsWith("chest:");
            int have = Held(stored, shown);
            void Move(int count) { if (stored) Progress.Retrieve(Shop, shown, count); else Progress.Store(Shop, shown, count); }
            string verb = stored ? "Retirar " : "Guardar ";
            Rect At(int i) => new Rect(frame.xMax - pad - (i + 1) * 104f * K + 4f * K, frame.yMax - 34f * K, 100f * K, 24f * K);
            Button(At(0), "do:moveall", verb + have, () => Move(have));
            if (have > 1) Button(At(1), "do:move", verb + 1, () => Move(1));
        }

        private static int Held(bool stored, Item item) => stored ? Progress.Hero.Stored.FirstOrDefault(s => s.item == item.id)?.count ?? 0 : Progress.Hero.Count(item.id);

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
                int few = item.kind == ItemKind.Ammo ? 10 : 1, many = item.kind == ItemKind.Ammo ? 100 : 5;
                Button(Slot(item.Wearable ? 0 : 1), "do:buy", "Comprar " + few, () => Progress.Buy(Shop, item, few));
                if (!item.Wearable) Button(Slot(0), "do:buy5", "Comprar " + many, () => Progress.Buy(Shop, item, many));
                return;
            }
            Button(Slot(have > 1 ? 1 : 0), "do:sell", discarding == key ? "Vender mesmo?" : "Vender 1", () => SellOne(key, item));
            if (have > 1 && item.Grade == 0) Button(Slot(0), "do:sellall", "Vender " + have, () => Progress.Sell(Shop, item, Progress.Hero.Count(item.id)));
        }

        /// <summary>Vende uma unidade. Peca refinada pede confirmacao: o grau vai embora junto.</summary>
        private void SellOne(string key, Item item)
        {
            if (item.Grade > 0 && discarding != key) { selected = discarding = key; return; }
            discarding = null;
            Progress.Sell(Shop, item, 1);
        }

        // ---------- fabricar
        /// <summary>Uma linha por receita: o que sai, o que gasta e o botao.</summary>
        private void Workshop(float x, float y)
        {
            ICharacterView hero = Progress.Hero;
            float size = 24f * zoom;
            foreach (Recipe r in Progress.Data.Tables.Crafting.recipes)
            {
                Item item = Progress.Data.Tables.Items[r.item];
                Cell(new Rect(x, y, slot, slot), null, item, r.count, false, null);
                float left = x + slot + 9f * K, line = y + 18f * K;
                Text(new Rect(left, y, 320f * K, 17f * K), $"{r.count} x {item.name}", 12f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
                string effects = Effects(item);
                Text(new Rect(left + Measure($"{r.count} x {item.name}", 12f, FontStyle.Bold).x + 10f * K, y, 240f * K, 17f * K), effects, 10f, FontStyle.Normal, item.level > hero.Level ? Accent : Muted, TextAnchor.MiddleLeft);
                foreach (Stack n in r.needs)
                {
                    int have = hero.Count(n.item);
                    string amount = $"{Progress.Data.Tables.Items[n.item].name} {have} / {n.count}";
                    Icon(new Rect(Mathf.Round(left), Mathf.Round(line), size * 0.75f, size * 0.75f), ItemArt.Current.Icon(n.item));
                    Text(new Rect(left + size * 0.75f + 4f * K, line, 200f * K, size * 0.75f), amount, 10.5f, FontStyle.Bold, have < n.count ? Accent : Ink, TextAnchor.MiddleLeft);
                    left += size * 0.75f + 16f * K + Measure(amount, 10.5f, FontStyle.Bold).x;
                }
                Price(new Vector2(left, line + size * 0.375f - 8f * K), r.gold, r.gold > hero.Gold);
                Refusal no = hero.CanCraft(r);
                Recipe chosen = r;
                if (no == Refusal.None) Button(new Rect(frame.xMax - pad - 90f * K, y + slot / 2f - 12f * K, 90f * K, 24f * K), "craft:" + r.id, "Fabricar", () => Progress.Craft(chosen));
                y += slot + 10f * K;
            }
            Text(new Rect(x, frame.yMax - 28f * K, frame.width, 16f * K), "Traga os materiais dos campos. A escolha da flecha em uso fica na janela do personagem (C).", 10.5f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
        }

        // ---------- refino
        private const int ForgeColumns = 5;
        private static Item[] Refinable() => Progress.Hero.Items.Select(s => Progress.Data.Tables.Items[s.item]).Where(i => i.refine != null && i.refine.Any).ToArray();

        /// <summary>Bancada do Dorn: pecas a esquerda; a direita, o que a escolhida ganha, quanto custa e a chance.</summary>
        private void Forge(float x, float y, float list, float right)
        {
            GameTables tables = Progress.Data.Tables;
            ICharacterView hero = Progress.Hero;
            float side = Mathf.Min(slot, list / ForgeColumns), wide = frame.xMax - pad - right;
            Item[] bag = Refinable();
            string[] body = ItemKind.Worn.Where(k => k != ItemKind.Charm).ToArray();
            Text(new Rect(x, y, list, 16f * K), "Em uso", 10.5f, FontStyle.Bold, Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < body.Length; i++)
            {
                string key = "worn:" + body[i];
                Item worn = hero.Worn(body[i]);
                Cell(new Rect(x + i * side, y + 20f * K, side, side), key, worn, 1, selected == key, () => Choose(key), worn != null && (worn.refine == null || !worn.refine.Any));
            }
            float below = y + 28f * K + side;
            Text(new Rect(x, below, list, 16f * K), bag.Length > 0 ? "Na mochila" : "Nenhuma outra peça na mochila", 10.5f, FontStyle.Bold, Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < bag.Length; i++)
            {
                string key = "bag:" + bag[i].id;
                Cell(new Rect(x + i % ForgeColumns * side, below + 20f * K + i / ForgeColumns * side, side, side), key, bag[i], hero.Count(bag[i].id), selected == key, () => Choose(key));
            }

            Text(new Rect(x, frame.yMax - 28f * K, frame.width, 16f * K), "Se o refino falhar, você perde os minerais e as moedas. A peça nunca quebra nem perde grau.", 10.5f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);

            Item piece = Resolve(selected);
            if (piece == null) { Text(new Rect(right, y, wide, 16f * K), "Escolha uma peça para refinar.", 12f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft); return; }
            bool wearing = selected.StartsWith("worn:");
            RefineStep step = tables.Refining.Next(piece);
            Item next = step == null ? null : tables.Items[Refining.Id(piece.Origin, piece.Grade + 1)];
            var icon = new Rect(right, y, slot, slot);
            Cell(icon, null, piece, 1, false, null);
            float glow = 1f - (Time.unscaledTime - forgedAt) / 0.8f;
            if (glow > 0f) { Color c = forgedWell ? new Color(1f, 0.86f, 0.36f, glow * 0.75f) : new Color(0.35f, 0.32f, 0.4f, glow * 0.6f); GUI.DrawTexture(icon, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, 4f * K); }
            float tx = right + slot + 8f * K;
            Text(new Rect(tx, y, wide, 18f * K), piece.name, 12.5f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Text(new Rect(tx, y + 18f * K, wide, 16f * K), Effects(piece), 10.5f, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
            y += slot + 10f * K;
            if (next == null) Text(new Rect(right, y, wide, 18f * K), Progress.Explain(piece.Grade > 0 ? Refusal.RefineAtMax : Refusal.NotRefinable), 11f, FontStyle.Bold, Muted, TextAnchor.MiddleLeft);
            else
            {
                Text(new Rect(right, y, wide, 16f * K), "Próximo grau: +" + next.Grade, 11.5f, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
                Text(new Rect(right, y + 16f * K, wide, 16f * K), Gains(piece, next), 11f, FontStyle.Bold, Better, TextAnchor.MiddleLeft);
                y += 38f * K;
                float cx = right;
                foreach (Stack n in step.needs)
                {
                    int have = hero.Count(n.item);
                    float size = 24f * zoom;
                    Icon(new Rect(Mathf.Round(cx), Mathf.Round(y), size, size), ItemArt.Current.Icon(n.item));
                    string amount = have + " / " + n.count;
                    Text(new Rect(cx + size + 4f * K, y, 80f * K, size), amount, 11.5f, FontStyle.Bold, have < n.count ? Accent : Ink, TextAnchor.MiddleLeft);
                    cx += size + 18f * K + Measure(amount, 11.5f, FontStyle.Bold).x;
                }
                Price(new Vector2(cx, y + 12f * zoom - 8f * K), step.gold, step.gold > hero.Gold);
                y += 24f * zoom + 8f * K;
                int chance = Mathf.RoundToInt(step.chance * 100f);
                Text(new Rect(right, y, wide, 24f * K), chance >= 100 ? "Sucesso garantido" : "Chance: " + chance + "%", 11.5f, FontStyle.Bold, chance >= 100 ? Better : Ink, TextAnchor.MiddleLeft);
                Refusal no = hero.CanRefine(piece, wearing);
                if (no == Refusal.None) Button(new Rect(right + wide - 100f * K, y, 100f * K, 24f * K), "do:refine", "Refinar", () => Hammer(piece, wearing));
                else Text(new Rect(right, y, wide, 24f * K), Progress.Explain(no), 10.5f, FontStyle.Bold, Accent, TextAnchor.MiddleRight);
                y += 38f * K;
            }
            Heritage(piece, wearing, right, y, wide);
        }

        /// <summary>Oferece passar para esta peca o maior grau que outra do mesmo lugar tiver.</summary>
        private void Heritage(Item piece, bool wearing, float x, float y, float width)
        {
            ICharacterView hero = Progress.Hero;
            Item worn = wearing ? null : hero.Worn(piece.kind);
            Item from = hero.Items.Select(s => Progress.Data.Tables.Items[s.item]).Where(i => i.kind == piece.kind).Append(worn).Where(i => i != null && i.Grade > piece.Grade && i.Origin != piece.Origin).OrderByDescending(i => i.Grade).FirstOrDefault();
            if (from == null || piece.refine == null || !piece.refine.Any) return;
            bool fromWorn = from == worn;
            int cost = Progress.Data.Tables.Refining.InheritCost(piece);
            Text(new Rect(x, y, width, 16f * K), $"Passar o +{from.Grade} de {Progress.Data.Tables.Items[from.Origin].name} para esta peça", 10.5f, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
            Price(new Vector2(x, y + 21f * K), cost, cost > hero.Gold);
            Button(new Rect(x + width - 100f * K, y + 18f * K, 100f * K, 24f * K), "do:inherit", "Passar grau", () =>
            {
                if (!Progress.Inherit(from, fromWorn, piece, wearing)) return;
                if (!wearing) selected = "bag:" + Refining.Id(piece.Origin, from.Grade);
                forgedAt = Time.unscaledTime; forgedWell = true;
            });
        }

        private void Choose(string key) { selected = key; forgedAt = -9f; }

        private void Hammer(Item piece, bool wearing)
        {
            RefineResult r = Progress.Refine(piece, wearing);
            if (r.refusal != Refusal.None) return;
            forgedAt = Time.unscaledTime;
            forgedWell = r.success;
            if (!wearing) selected = "bag:" + r.item;
        }

        private static string Gains(Item now, Item next)
        {
            var parts = new List<string>();
            void Add(string name, int a, int b) { if (a != b) parts.Add($"{name} +{a}  >  +{b}"); }
            Add("Ataque", now.attack, next.attack); Add("Vida", now.maxHp, next.maxHp); Add("Esquiva", now.evasion, next.evasion);
            return string.Join("   ", parts);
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

        private void Grid(float x, float y, Func<Item, bool> dim, Action<Item> primary) => Grid(x, y, Progress.Hero.Items, Rules.Bag.Slots, "bag:", dim, primary);

        private void Grid(float x, float y, IReadOnlyList<Stack> items, int slots, string owner, Func<Item, bool> dim, Action<Item> primary)
        {
            for (int i = 0; i < slots; i++)
            {
                var r = new Rect(x + i % Columns * slot, y + i / Columns * slot, slot, slot);
                if (i >= items.Count) { Cell(r, null, null, 0, false, null); continue; }
                Item item = Progress.Data.Tables.Items[items[i].item];
                string key = owner + item.id;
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
            if (key.StartsWith("chest:")) return Held(true, Progress.Data.Tables.Items[id]) > 0 ? Progress.Data.Tables.Items[id] : null;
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
            if (i.cure) parts.Add("Tira o veneno");
            if (!string.IsNullOrEmpty(i.element)) parts.Add("Elemento " + Elements.Name(i.element));
            if (i.attack > 0) parts.Add("Ataque +" + i.attack);
            if (i.range > 0f) parts.Add("Alcance " + i.range.ToString("0.#"));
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
            if (item.Grade > 0) Outlined(new Vector2(r.x + 13f * K, r.y + 2f * K), "+" + item.Grade, 11f, new Color32(255, 244, 196, 255), TextAnchor.UpperCenter);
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
