using System.Collections.Generic;
using UnityEngine;

namespace Solverde
{
    /// <summary>Desenho da interface no estilo do jogo (pergaminho creme, borda vinho). So vale dentro de OnGUI, no evento Repaint.</summary>
    public static class Paint
    {
        public static readonly Color Paper = new Color32(251, 243, 223, 255), Border = new Color32(91, 58, 63, 255), Ink = new Color32(59, 42, 63, 255), Accent = new Color32(160, 58, 63, 255), Better = new Color32(58, 122, 52, 255);
        public static readonly Color Muted = new Color32(128, 103, 124, 255), Gold = new Color32(255, 227, 154, 255);

        /// <summary>Tamanho de uma unidade da interface: 1 em 720 linhas.</summary>
        public static float K { get; private set; }
        private static GUIStyle label;

        public static void Begin()
        {
            if (label == null) label = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
            K = Screen.height / 720f;
        }

       public static void Bar(Rect r, float part, Color fill)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color32(36, 26, 51, 255), 0f, 2f * K);
            float b = Mathf.Max(1f, 1.2f * K);
            GUI.DrawTexture(new Rect(r.x + b, r.y + b, (r.width - 2f * b) * Mathf.Clamp01(part), r.height - 2f * b), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill, 0f, 0f);
        }

        public static Vector2 ToGui(Vector3 world) { Vector2 p = WorldView.Current.WorldToScreen(world); return new Vector2(p.x, Screen.height - p.y); }

        /// <summary>Texto com contorno escuro, centralizado sob um ponto do mundo.</summary>
        public static void Outlined(Vector3 world, float drop, string text, float size, Color color) { Vector2 p = ToGui(world); Outlined(new Vector2(p.x, p.y + drop), text, size, color, TextAnchor.UpperCenter); }

        public static void Outlined(Vector2 p, string text, float size, Color color, TextAnchor anchor)
        {
            var r = new Rect(anchor == TextAnchor.UpperLeft ? p.x : p.x - 200f * K, p.y, 400f * K, (size + 6f) * K);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Text(new Rect(r.x + Mathf.Cos(a) * 1.3f * K, r.y + Mathf.Sin(a) * 1.3f * K, r.width, r.height), text, size, FontStyle.Bold, new Color(0.14f, 0.1f, 0.2f, color.a), anchor); }
            Text(r, text, size, FontStyle.Bold, color, anchor);
        }

        public static Rect SignRect(string text, Vector3 world)
        {
            Vector2 p = ToGui(world);
            float w = Measure(text, 10f, FontStyle.Bold).x + 14f * K;
            return new Rect(p.x - w / 2f, p.y - 16f * K, w, 16f * K);
        }

        /// <summary>Quanto a placa precisa subir para nao cobrir nenhuma das que ja tem lugar.</summary>
        public static float LiftOver(Rect sign, IReadOnlyList<Rect> placed, float gap)
        {
            float start = sign.y;
            for (int i = 0; i < placed.Count; i++)
            {
                Rect p = placed[i];
                if (sign.x >= p.xMax + gap || sign.xMax + gap <= p.x || sign.y >= p.yMax + gap || sign.yMax + gap <= p.y) continue;
                float above = p.y - gap - sign.height;
                // so repete se subiu de verdade: o arredondamento podia manter as duas encostadas e travar o jogo aqui
                if (!(above < sign.y)) continue;
                sign.y = above;
                i = -1; // subiu: confere todas de novo
            }
            return start - sign.y;
        }

        public static void Sign(string text, Rect r)
        {
            Panel(r);
            Text(r, text, 10f, FontStyle.Bold, Border, TextAnchor.MiddleCenter);
        }

        public static void Panel(Rect r) => Box(r, Border, Paper, 1.5f, 5f);

        public static void Box(Rect r, Color edge, Color fill, float line, float round)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, edge, 0f, round * K);
            float b = line * K;
            GUI.DrawTexture(new Rect(r.x + b, r.y + b, r.width - 2f * b, r.height - 2f * b), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill, 0f, (round - 1f) * K);
        }

        /// <summary>Moedas do jogador, alinhadas pela direita.</summary>
        public static void Purse(float right, float y)
        {
            string gold = Progress.Hero.Gold.ToString();
            float w = Measure(gold, 11.5f, FontStyle.Bold).x;
            Text(new Rect(right - w, y, w, 16f * K), gold, 11.5f, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
            Icon(new Rect(right - w - 18f * K, y + 1f * K, 14f * K, 14f * K), ItemArt.Current.coin);
        }

        public static void Icon(Rect r, Sprite sprite, float alpha = 1f) => Icon(r, sprite, new Rect(0f, 0f, sprite.rect.width, sprite.rect.height), alpha);

        /// <summary>Desenha so um trecho do sprite, em pixels a partir do canto inferior esquerdo.</summary>
        public static void Icon(Rect r, Sprite sprite, Rect part, float alpha = 1f)
        {
            Texture2D t = sprite.texture;
            var uv = new Rect(sprite.rect.x + part.x, sprite.rect.y + part.y, part.width, part.height);
            Color before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTextureWithTexCoords(r, t, new Rect(uv.x / t.width, uv.y / t.height, uv.width / t.width, uv.height / t.height));
            GUI.color = before;
        }

        private static void Prepare(float size, FontStyle style) { label.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * K)); label.fontStyle = style; }
        public static Vector2 Measure(string text, float size, FontStyle style) { Prepare(size, style); return label.CalcSize(new GUIContent(text)); }
        public static void Text(Rect r, string text, float size, FontStyle style, Color color, TextAnchor anchor) { Prepare(size, style); label.alignment = anchor; label.normal.textColor = color; GUI.Label(r, text, label); }
    }
}
