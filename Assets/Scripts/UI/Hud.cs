using UnityEngine;

namespace Solverde
{
    /// <summary>Interface da demonstracao: nomes, placas de comercio e dialogo (pergaminho creme, borda vinho).</summary>
    public class Hud : MonoBehaviour
    {
        private static readonly Color Paper = new Color32(251, 243, 223, 255), Border = new Color32(91, 58, 63, 255), Ink = new Color32(59, 42, 63, 255), Accent = new Color32(160, 58, 63, 255);

        [SerializeField] private Transform player;
        [SerializeField] private string playerName = "Aventureiro";
        private NpcController speaker;
        private int line;
        private float k;
        private GUIStyle label;

        public NpcController Hovered { get; set; }
        public bool IsTalking => speaker != null;

        public void SetPlayer(Transform t) => player = t;

        public void Open(NpcController npc, Vector2 from) { if (npc.lines == null || npc.lines.Length == 0) return; speaker = npc; line = 0; npc.BeginTalk(from); }
        public void Advance() { if (++line >= speaker.lines.Length) CloseDialogue(); }
        public void CloseDialogue() { if (speaker != null) speaker.EndTalk(); speaker = null; }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || WorldView.Current == null) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
            k = Screen.height / 720f;

            foreach (NpcController npc in NpcController.All)
                if (!string.IsNullOrEmpty(npc.sign) && npc != speaker) Sign(npc);
            if (player != null) Name(player.position, playerName, Color.white);
            if (Hovered != null) Name(Hovered.transform.position, Hovered.displayName, new Color32(255, 227, 154, 255));

            const string help = "Clique para andar ou falar.  Roda do mouse: zoom.  Animações: 1 ataque, 2 habilidade, 3 dano, 4 queda";
            float w = Measure(help, 10.5f, FontStyle.Normal).x + 24f * k;
            Panel(new Rect(10f * k, 10f * k, w, 44f * k));
            Text(new Rect(22f * k, 14f * k, w, 20f * k), WorldMap.Current.Data.name, 15f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Text(new Rect(22f * k, 33f * k, w, 16f * k), help, 10.5f, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);

            if (speaker != null) Dialogue();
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

        private void Name(Vector3 world, string text, Color color)
        {
            Vector2 p = ToGui(world);
            var r = new Rect(p.x - 100f * k, p.y + 3f * k, 200f * k, 16f * k);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Text(new Rect(r.x + Mathf.Cos(a) * 1.3f * k, r.y + Mathf.Sin(a) * 1.3f * k, r.width, r.height), text, 10f, FontStyle.Bold, new Color32(36, 26, 51, 255), TextAnchor.MiddleCenter); }
            Text(r, text, 10f, FontStyle.Bold, color, TextAnchor.MiddleCenter);
        }

        private void Sign(NpcController npc)
        {
            Vector2 p = ToGui(npc.transform.position + Vector3.up * 1.95f);
            float w = Measure(npc.sign, 10f, FontStyle.Bold).x + 14f * k;
            var r = new Rect(p.x - w / 2f, p.y - 16f * k, w, 16f * k);
            Panel(r);
            Text(r, npc.sign, 10f, FontStyle.Bold, Border, TextAnchor.MiddleCenter);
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
