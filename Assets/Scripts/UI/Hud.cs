using System;
using System.Collections.Generic;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Interface: nomes, placas, dialogo, vida, numeros de dano e troca de mapa (pergaminho creme, borda vinho).</summary>
    public class Hud : MonoBehaviour
    {
        private static readonly Color Paper = new Color32(251, 243, 223, 255), Border = new Color32(91, 58, 63, 255), Ink = new Color32(59, 42, 63, 255), Accent = new Color32(160, 58, 63, 255);

        [SerializeField] private Transform player;
        [SerializeField] private string playerName = "Aventureiro";
        private const float FadeSeconds = 0.3f, FloatSeconds = 0.9f;
        private class Number { public Vector3 at; public string text; public Color color; public float size, age; }

        private readonly List<Number> numbers = new List<Number>();
        private Action afterFade;
        private float veil;
        private NpcController speaker;
        private int line;
        private float k;
        private GUIStyle label;

        public static Hud Current { get; private set; }
        public NpcController Hovered { get; set; }
        public MonsterController HoveredMonster { get; set; }
        public bool ShowDefeat { get; set; }
        public bool IsTalking => speaker != null;

        public void SetPlayer(Transform t) => player = t;

        public void Open(NpcController npc, Vector2 from) { if (npc.lines == null || npc.lines.Length == 0) return; speaker = npc; line = 0; npc.BeginTalk(from); }
        public void Advance() { if (++line >= speaker.lines.Length) CloseDialogue(); }
        public void CloseDialogue() { if (speaker != null) speaker.EndTalk(); speaker = null; }

        private void Awake() { Current = this; veil = 1f; }
        private void OnEnable() => Combatant.AnyStruck += AddNumber;
        private void OnDisable() => Combatant.AnyStruck -= AddNumber;

        /// <summary>Escurece a tela e entao executa a acao. A cena seguinte clareia sozinha.</summary>
        public void FadeOut(Action then) => afterFade = then;

        private void Update()
        {
            veil = Mathf.MoveTowards(veil, afterFade != null ? 1f : 0f, Time.deltaTime / FadeSeconds);
            if (afterFade != null && veil >= 1f) { Action action = afterFade; afterFade = null; action(); }
            for (int i = numbers.Count - 1; i >= 0; i--) if ((numbers[i].age += Time.deltaTime) > FloatSeconds) numbers.RemoveAt(i);
        }

        private void AddNumber(Combatant victim, HitResult hit)
        {
            bool hero = victim == PlayerController.Body;
            Color color = !hit.Landed ? new Color32(205, 214, 226, 255) : hero ? new Color32(255, 112, 96, 255) : hit.Critical ? new Color32(255, 214, 84, 255) : Color.white;
            numbers.Add(new Number { at = victim.Position + Vector2.up * victim.Height, text = hit.Landed ? hit.Damage.ToString() : "Errou", color = color, size = hit.Critical ? 21f : hit.Landed ? 16f : 12f });
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || WorldView.Current == null) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
            k = Screen.height / 720f;

            foreach (NpcController npc in NpcController.All)
                if (!string.IsNullOrEmpty(npc.sign) && npc != speaker) Sign(npc);
            foreach (MapExit exit in MapExit.All) Sign(exit.label, exit.transform.position + Vector3.up * 1.1f);
            foreach (MonsterController m in MonsterController.All) Monster(m);
            if (player != null) Name(player.position, playerName, Color.white);
            if (Hovered != null) Name(Hovered.transform.position, Hovered.displayName, new Color32(255, 227, 154, 255));

            foreach (Number n in numbers)
            {
                float t = n.age / FloatSeconds;
                Color c = n.color;
                c.a = Mathf.Clamp01((1f - t) * 3f);
                Outlined(n.at + Vector3.up * (0.25f + 0.9f * (1f - (1f - t) * (1f - t))), 0f, n.text, n.size, c);
            }

            string help = WorldMap.Current.HasMonsters ? "Clique em um monstro para atacar, ou no chão para fugir.  Roda do mouse: zoom.  Esc: parar" : "Clique para andar ou falar.  Roda do mouse: zoom.  Animações: 1 ataque, 2 habilidade, 3 dano, 4 queda";
            float w = Measure(help, 10.5f, FontStyle.Normal).x + 24f * k;
            Panel(new Rect(10f * k, 10f * k, w, 44f * k));
            Text(new Rect(22f * k, 14f * k, w, 20f * k), WorldMap.Current.Data.name, 15f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Text(new Rect(22f * k, 33f * k, w, 16f * k), help, 10.5f, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);

            Health();

            if (speaker != null) Dialogue();
            if (ShowDefeat) Defeat();
            if (veil > 0f) GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.086f, 0.07f, 0.12f, veil), 0f, 0f);
        }

        private void Monster(MonsterController m)
        {
            Fighter f = m.Body.Fighter;
            bool hovered = m == HoveredMonster;
            if (m.Body.Dead || !hovered && f.Hp >= f.Stats.maxHp) return;
            Vector2 p = ToGui(m.transform.position);
            Bar(new Rect(p.x - 24f * k, p.y + 5f * k, 48f * k, 6f * k), (float)f.Hp / f.Stats.maxHp, new Color32(207, 74, 66, 255));
            if (hovered) Outlined(m.transform.position, 12f * k, m.Body.DisplayName, 10f, m.Data.aggressive ? new Color32(255, 160, 130, 255) : new Color32(255, 227, 154, 255));
        }

        private void Health()
        {
            Fighter f = PlayerController.Body.Fighter;
            float part = (float)f.Hp / f.Stats.maxHp;
            var r = new Rect(10f * k, 59f * k, 190f * k, 28f * k);
            Panel(r);
            Text(new Rect(r.x + 10f * k, r.y, 30f * k, r.height), "Vida", 10.5f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Bar(new Rect(r.x + 40f * k, r.y + 10f * k, 86f * k, 8f * k), part, part > 0.3f ? new Color32(98, 171, 77, 255) : new Color32(207, 74, 66, 255));
            Text(new Rect(r.x, r.y, r.width - 9f * k, r.height), f.Hp + " / " + f.Stats.maxHp, 10.5f, FontStyle.Bold, Ink, TextAnchor.MiddleRight);
        }

        private void Bar(Rect r, float part, Color fill)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color32(36, 26, 51, 255), 0f, 2f * k);
            float b = Mathf.Max(1f, 1.2f * k);
            GUI.DrawTexture(new Rect(r.x + b, r.y + b, (r.width - 2f * b) * Mathf.Clamp01(part), r.height - 2f * b), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill, 0f, 0f);
        }

        private void Defeat()
        {
            float w = 330f * k, h = 78f * k, x = (Screen.width - w) / 2f, y = Screen.height * 0.3f;
            Panel(new Rect(x, y, w, h));
            Text(new Rect(x, y + 14f * k, w, 22f * k), "Você caiu em combate", 16f, FontStyle.Bold, Accent, TextAnchor.MiddleCenter);
            Text(new Rect(x, y + 44f * k, w, 18f * k), "Clique para acordar na praça de Solverde", 11.5f, FontStyle.Normal, Ink, TextAnchor.MiddleCenter);
        }

        private void Dialogue()
        {
            float w = Mathf.Min(520f * k, Screen.width - 40f * k), h = 92f * k, x = (Screen.width - w) / 2f, y = Screen.height - h - 22f * k;
            Panel(new Rect(x, y, w, h));
            Text(new Rect(x + 18f * k, y + 12f * k, w, 20f * k), speaker.displayName, 14f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Text(new Rect(x + 18f * k, y + 38f * k, w, 20f * k), speaker.lines[line], 14f, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
            Text(new Rect(x + 18f * k, y + 64f * k, w, 18f * k), line < speaker.lines.Length - 1 ? "Clique para continuar" : "Clique para fechar", 10.5f, FontStyle.Normal, new Color32(128, 103, 124, 255), TextAnchor.MiddleLeft);
        }

        private Vector2 ToGui(Vector3 world) { Vector2 p = WorldView.Current.WorldToScreen(world); return new Vector2(p.x, Screen.height - p.y); }

        private void Name(Vector3 world, string text, Color color) => Outlined(world, 3f * k, text, 10f, color);

        private void Outlined(Vector3 world, float drop, string text, float size, Color color)
        {
            Vector2 p = ToGui(world);
            var r = new Rect(p.x - 100f * k, p.y + drop, 200f * k, (size + 6f) * k);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Text(new Rect(r.x + Mathf.Cos(a) * 1.3f * k, r.y + Mathf.Sin(a) * 1.3f * k, r.width, r.height), text, size, FontStyle.Bold, new Color(0.14f, 0.1f, 0.2f, color.a), TextAnchor.MiddleCenter); }
            Text(r, text, size, FontStyle.Bold, color, TextAnchor.MiddleCenter);
        }

        private void Sign(NpcController npc) => Sign(npc.sign, npc.transform.position + Vector3.up * 1.95f);

        private void Sign(string text, Vector3 world)
        {
            Vector2 p = ToGui(world);
            float w = Measure(text, 10f, FontStyle.Bold).x + 14f * k;
            var r = new Rect(p.x - w / 2f, p.y - 16f * k, w, 16f * k);
            Panel(r);
            Text(r, text, 10f, FontStyle.Bold, Border, TextAnchor.MiddleCenter);
        }

        private void Panel(Rect r)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Border, 0f, 5f * k);
            float b = 1.5f * k;
            GUI.DrawTexture(new Rect(r.x + b, r.y + b, r.width - 2f * b, r.height - 2f * b), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Paper, 0f, 4f * k);
        }

        private void Prepare(float size, FontStyle style) { label.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * k)); label.fontStyle = style; }
        private Vector2 Measure(string text, float size, FontStyle style) { Prepare(size, style); return label.CalcSize(new GUIContent(text)); }
        private void Text(Rect r, string text, float size, FontStyle style, Color color, TextAnchor anchor) { Prepare(size, style); label.alignment = anchor; label.normal.textColor = color; GUI.Label(r, text, label); }
    }
}
