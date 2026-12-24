using System;
using System.Collections.Generic;
using System.Linq;
using Solverde.Rules;
using UnityEngine;
using static Solverde.Paint;

namespace Solverde
{
    /// <summary>Interface: nomes, placas, dialogo, vida, numeros de dano e troca de mapa (pergaminho creme, borda vinho).</summary>
    public class Hud : MonoBehaviour
    {


        [SerializeField] private Transform player;
        [SerializeField] private string playerName = "Aventureiro";
        private const float FadeSeconds = 0.3f, FloatSeconds = 0.9f, NoticeSeconds = 5f;
        private class Number { public Vector3 at; public string text; public Color color; public float size, age; }

        private class Notice { public string text; public float age; }

        private readonly List<Notice> notices = new List<Notice>();
        private readonly List<Number> numbers = new List<Number>();
        private readonly Dictionary<UnityEngine.Object, float> signLifts = new Dictionary<UnityEngine.Object, float>();
        private Action afterFade;
        private float veil;
        private NpcController speaker;
        private int line;

        public static Hud Current { get; private set; }
        public NpcController Hovered { get; set; }
        public MonsterController HoveredMonster { get; set; }
        public LootDrop HoveredLoot { get; set; }
        /// <summary>Lugar das placas no ultimo quadro desenhado.</summary>
        public List<Rect> SignRects { get; } = new List<Rect>();
        public Windows Windows { get; } = new Windows();
        public bool ShowDefeat { get; set; }
        public bool IsTalking => speaker != null;

        public void SetPlayer(Transform t) => player = t;

        private Talk talk;

        public void Open(NpcController npc, Vector2 from)
        {
            talk = Talk.With(npc);
            if (talk.Lines == null || talk.Lines.Length == 0) return;
            speaker = npc; line = 0; npc.BeginTalk(from);
        }
        /// <summary>Fala so com texto, como o agradecimento depois de um favor.</summary>
        public void Say(string npc, string[] lines)
        {
            NpcController who = NpcController.All.FirstOrDefault(n => n.displayName == npc);
            if (who == null) return;
            talk = new Talk { Lines = lines }; speaker = who; line = 0; who.BeginTalk(PlayerController.Body.Position);
        }
        /// <summary>Proxima fala; depois da ultima, vem a proposta ou a loja de quem falava.</summary>
        public void Advance()
        {
            if (++line < talk.Lines.Length) return;
            string npc = speaker.displayName;
            CloseDialogue();
            if (talk.Offer != null) Windows.Propose(talk.Offer);
            else if (Progress.Data.Tables.Shops.TryGetValue(npc, out Shop shop)) Windows.OpenShop(shop);
        }
        public void CloseDialogue() { if (speaker != null) speaker.EndTalk(); speaker = null; }

        private void Awake() { Current = this; veil = 1f; }
        private void OnEnable() { Combatant.AnyStruck += AddNumber; Combatant.AnyCast += Announce; Combatant.AnyBled += AddPoison; Combatant.AnyPulsed += AddPulse; }
        private void OnDisable() { Combatant.AnyStruck -= AddNumber; Combatant.AnyCast -= Announce; Combatant.AnyBled -= AddPoison; Combatant.AnyPulsed -= AddPulse; }
        private void Announce(Combatant who, SkillDef skill, Combatant target) => Float(who.Position + Vector2.up * (who.Height + 0.3f), skill.name + "!", Gold, 13f);

        /// <summary>Escurece a tela e entao executa a acao. A cena seguinte clareia sozinha.</summary>
        public void FadeOut(Action then) => afterFade = then;

        private void Update()
        {
            veil = Mathf.MoveTowards(veil, afterFade != null ? 1f : 0f, Time.deltaTime / FadeSeconds);
            if (afterFade != null && veil >= 1f) { Action action = afterFade; afterFade = null; action(); }
            while (Progress.Notices.Count > 0) { notices.Add(new Notice { text = Progress.Notices.Dequeue() }); if (notices.Count > 5) notices.RemoveAt(0); }
            for (int i = notices.Count - 1; i >= 0; i--) if ((notices[i].age += Time.deltaTime) > NoticeSeconds) notices.RemoveAt(i);
            for (int i = numbers.Count - 1; i >= 0; i--) if ((numbers[i].age += Time.deltaTime) > FloatSeconds) numbers.RemoveAt(i);
        }

        private void AddNumber(Combatant victim, HitResult hit)
        {
            bool hero = victim == PlayerController.Body;
            Color color = !hit.Landed ? new Color32(205, 214, 226, 255) : hero ? new Color32(255, 112, 96, 255) : hit.Critical ? new Color32(255, 214, 84, 255) : Color.white;
            // o elemento do golpe vale mais ou menos neste alvo: numero laranja e maior, ou apagado
            float edge = hit.Landed && victim.LastAttacker != null ? Elements.Rate(victim.LastAttacker.Fighter.Stats.element, victim.Fighter.Stats.element) : 1f;
            if (edge > 1f) { Float(victim.Position + Vector2.up * victim.Height, hit.Damage + "!", new Color32(255, 158, 66, 255), hit.Critical ? 23f : 19f); return; }
            if (edge < 1f) { Float(victim.Position + Vector2.up * victim.Height, hit.Damage.ToString(), new Color32(150, 160, 178, 255), 13f); return; }
            Float(victim.Position + Vector2.up * victim.Height, hit.Landed ? hit.Damage.ToString() : "Errou", color, hit.Critical ? 21f : hit.Landed ? 16f : 12f);
        }

        private void AddPoison(Combatant victim, int lost) => Float(victim.Position + Vector2.up * victim.Height, lost.ToString(), Venom, 14f);
        private void AddPulse(Combatant who, int won) { if (won > 0) Float(who.Position + Vector2.up * (who.Height * 0.8f), "+" + won, Fx.Green, 12f); }
        private static readonly Color Venom = new Color32(207, 150, 235, 255);

        /// <summary>Texto que sobe e some sobre um ponto do mundo.</summary>
        public void Float(Vector2 at, string text, Color color, float size) => numbers.Add(new Number { at = at, text = text, color = color, size = size });

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || WorldView.Current == null) return;
            Begin();
            float k = K;

            Signs();
            foreach (MonsterController m in MonsterController.All) Monster(m);
            foreach (MonsterController m in MonsterController.All) Channel(m.Body);
            if (player != null) Name(player.position, playerName, Color.white);
            if (HoveredLoot != null) Name(HoveredLoot.Position, HoveredLoot.Item.name, Color.white);
            if (Hovered != null) Name(Hovered.transform.position, Hovered.displayName, new Color32(255, 227, 154, 255));

            foreach (Number n in numbers)
            {
                float t = n.age / FloatSeconds;
                Color c = n.color;
                c.a = Mathf.Clamp01((1f - t) * 3f);
                Outlined(n.at + Vector3.up * (0.25f + 0.9f * (1f - (1f - t) * (1f - t))), 0f, n.text, n.size, c);
            }

            string help = WorldMap.Current.HasMonsters ? "Clique nos monstros para atacar e nos itens para pegar.  1 a 8: usar habilidade.  X: sentar.  I: mochila.  C: personagem.  K: habilidades.  Q: poção.  Esc: parar" : "Clique para andar ou falar.  I: mochila.  C: personagem.  K: habilidades.  Q: poção.  X: sentar.  Roda: zoom.  F1 a F4: animações";
            float w = Measure(help, 10.5f, FontStyle.Normal).x + 24f * k;
            Panel(new Rect(10f * k, 10f * k, w, 44f * k));
            Text(new Rect(22f * k, 14f * k, w, 20f * k), WorldMap.Current.Data.name, 15f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Text(new Rect(22f * k, 33f * k, w, 16f * k), help, 10.5f, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);

            Status();
            foreach (MonsterController m in MonsterController.All) Boss(m);
            for (int i = 0; i < notices.Count; i++) Outlined(new Vector2(22f * k, Screen.height - (30f + 17f * (notices.Count - 1 - i)) * k), notices[i].text, 11.5f, new Color(1f, 0.93f, 0.72f, Mathf.Clamp01(NoticeSeconds - notices[i].age)), TextAnchor.UpperLeft);

            if (PlayerController.Body != null && PlayerController.Body.GetComponent<PlayerController>().Aiming) Outlined(new Vector2(Screen.width / 2f, Screen.height * 0.16f), "Clique onde as flechas vão cair.  Botão direito ou Esc: desistir", 13f, Gold, TextAnchor.UpperCenter);
            Windows.Draw(GameInput.Pointer, speaker == null && !ShowDefeat);
            if (speaker != null) Dialogue();
            if (ShowDefeat) Defeat();
            if (veil > 0f) GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.086f, 0.07f, 0.12f, veil), 0f, 0f);
        }

        private void Monster(MonsterController m)
        {
            float k = K;
            Fighter f = m.Body.Fighter;
            bool hovered = m == HoveredMonster;
            if (m.Body.Dead || m.Lurking || !hovered && f.Hp >= f.Stats.maxHp && f.Effects.Count == 0) return;
            Vector2 p = ToGui(m.transform.position);
            Bar(new Rect(p.x - 24f * k, p.y + 5f * k, 48f * k, 6f * k), (float)f.Hp / f.Stats.maxHp, new Color32(207, 74, 66, 255));
            for (int i = 0; i < f.Effects.Count; i++) Icon(new Rect(p.x + (27f + 16f * i) * k, p.y + 1f * k, 14f * k, 14f * k), SkillArt.Current.Icon(f.Effects[i].Id));
            if (hovered) Outlined(m.transform.position, 12f * k, m.Body.DisplayName + Nature(f.Stats.element) + (m.Bag.Count > 0 ? $" (carrega {m.Bag.Count})" : ""), 10f, m.Data.Has(MonsterTraits.Aggressive) ? new Color32(255, 160, 130, 255) : new Color32(255, 227, 154, 255));
        }

        /// <summary>Elemento e fraqueza, ao lado do nome.</summary>
        private static string Nature(string element)
        {
            if (string.IsNullOrEmpty(element)) return "";
            string weak = Elements.Weakness(element);
            return "  " + Elements.Name(element) + (weak != null ? ", fraco contra " + Elements.Name(weak) : "");
        }

        /// <summary>Nome da habilidade e barra de preparo sobre a cabeca do monstro.</summary>
        private void Channel(Combatant who)
        {
            if (who.Channeling == null || who.Dead) return;
            float k = K;
            Vector2 p = ToGui(who.Position + Vector2.up * (who.Height + 0.25f));
            Outlined(new Vector2(p.x, p.y - 22f * k), who.Channeling.name + "!", 13f, new Color32(255, 150, 120, 255), TextAnchor.UpperCenter);
            Bar(new Rect(p.x - 40f * k, p.y - 3f * k, 80f * k, 7f * k), who.ChannelPart, new Color32(241, 204, 90, 255));
        }

        /// <summary>Barra larga do chefe, enquanto ele luta ou esta sob o cursor.</summary>
        private void Boss(MonsterController m)
        {
            if (!m.Data.boss || m.Body.Dead || m.State != MonsterState.Chase && m.State != MonsterState.Attack && m != HoveredMonster) return;
            float k = K;
            Fighter f = m.Body.Fighter;
            var r = new Rect((Screen.width - 340f * k) / 2f, 62f * k, 340f * k, 42f * k);
            Panel(r);
            Text(new Rect(r.x + 14f * k, r.y + 5f * k, r.width, 18f * k), m.Data.name + ", " + (string.IsNullOrEmpty(m.Data.title) ? "o chefe" : m.Data.title) + Nature(f.Stats.element), 13f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Text(new Rect(r.x, r.y + 5f * k, r.width - 14f * k, 18f * k), f.Hp + " / " + f.Stats.maxHp, 10.5f, FontStyle.Bold, Ink, TextAnchor.MiddleRight);
            Bar(new Rect(r.x + 14f * k, r.y + 25f * k, r.width - 28f * k, 9f * k), (float)f.Hp / f.Stats.maxHp, new Color32(207, 74, 66, 255));
        }

        /// <summary>Abaixo disso o contador de flechas fica vermelho.</summary>
        private const int FewArrows = 20;

        private void Status()
        {
            float k = K;
            Fighter f = PlayerController.Body.Fighter;
            ICharacterView hero = Progress.Hero;
            float part = (float)f.Hp / f.Stats.maxHp;
            var r = new Rect(10f * k, 59f * k, 214f * k, 100f * k);
            Panel(r);
            Text(new Rect(r.x + 12f * k, r.y + 5f * k, 120f * k, 16f * k), hero.Class.name + "  Nv. " + hero.Level, 11.5f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Purse(r.xMax - 10f * k, r.y + 5f * k);
            Effect venom = f.Effects.FirstOrDefault(e => e.Drain > 0f), ill = f.Effects.FirstOrDefault(e => e.Stun) ?? venom;
            if (ill != null)
            {
                var tag = new Rect(r.x, r.yMax + 6f * k, 126f * k, 24f * k);
                Panel(tag);
                Icon(new Rect(tag.x + 9f * k, tag.y + 4f * k, 16f * k, 16f * k), SkillArt.Current.Icon(ill.Id));
                Text(new Rect(tag.x + 30f * k, tag.y, tag.width, tag.height), (ill.Stun ? "Atordoado  " : "Envenenado  ") + Mathf.CeilToInt(ill.Left) + " s", 10.5f, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
            }
            if (hero.Archery)
            {
                Item arrow = hero.Arrow;
                int left = arrow == null ? 0 : hero.Count(arrow.id);
                bool few = left < FewArrows;
                string text = arrow == null ? "Sem flechas" : left.ToString();
                var tag = new Rect(r.xMax + 6f * k, r.y, Measure(text, 12f, FontStyle.Bold).x + (arrow == null ? 22f : 46f) * k, 26f * k);
                Panel(tag);
                if (arrow != null) Icon(new Rect(tag.x + 9f * k, tag.y + 4f * k, 18f * k, 18f * k), ItemArt.Current.Icon(arrow.id));
                Text(new Rect(tag.x, tag.y, tag.width - 11f * k, tag.height), text, 12f, FontStyle.Bold, few ? new Color32(207, 74, 66, 255) : Ink, TextAnchor.MiddleRight);
            }
            Meter(r, 24f, "Vida", part, venom != null ? new Color32(150, 92, 190, 255) : part > 0.3f ? new Color32(98, 171, 77, 255) : new Color32(207, 74, 66, 255), f.Hp + " / " + f.Stats.maxHp);
            Meter(r, 42f, "Energia", f.Stats.maxEnergy > 0 ? f.Energy / f.Stats.maxEnergy : 0f, new Color32(74, 128, 214, 255), (int)f.Energy + " / " + f.Stats.maxEnergy);
            Meter(r, 60f, "Exp", hero.AtMaxLevel ? 1f : (float)hero.Exp / hero.ExpToNext, new Color32(226, 170, 62, 255), hero.AtMaxLevel ? "Máximo" : hero.Exp + " / " + hero.ExpToNext);
            Meter(r, 78f, "Classe " + hero.ClassLevel, hero.AtMaxClassLevel ? 1f : (float)hero.ClassExp / hero.ClassExpToNext, new Color32(176, 112, 206, 255), hero.AtMaxClassLevel ? "Máximo" : hero.ClassExp + " / " + hero.ClassExpToNext);
        }

        private static void Meter(Rect r, float y, string name, float part, Color fill, string value)
        {
            float k = K;
            Text(new Rect(r.x + 12f * k, r.y + y * k, 62f * k, 16f * k), name, 10.5f, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
            Bar(new Rect(r.x + 74f * k, r.y + (y + 4f) * k, 58f * k, 8f * k), part, fill);
            Text(new Rect(r.x, r.y + y * k, r.width - 10f * k, 16f * k), value, 10.5f, FontStyle.Bold, Ink, TextAnchor.MiddleRight);
        }

        private void Defeat()
        {
            float k = K;
            float w = 330f * k, h = 78f * k, x = (Screen.width - w) / 2f, y = Screen.height * 0.3f;
            Panel(new Rect(x, y, w, h));
            Text(new Rect(x, y + 14f * k, w, 22f * k), "Você caiu em combate", 16f, FontStyle.Bold, Accent, TextAnchor.MiddleCenter);
            Text(new Rect(x, y + 44f * k, w, 18f * k), "Clique para acordar na praça de Solverde", 11.5f, FontStyle.Normal, Ink, TextAnchor.MiddleCenter);
        }

        private void Dialogue()
        {
            float k = K;
            float w = Mathf.Min(520f * k, Screen.width - 40f * k), h = 92f * k, x = (Screen.width - w) / 2f, y = Screen.height - h - 22f * k;
            Panel(new Rect(x, y, w, h));
            Text(new Rect(x + 18f * k, y + 12f * k, w, 20f * k), speaker.displayName, 14f, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
            Text(new Rect(x + 18f * k, y + 38f * k, w, 20f * k), talk.Lines[line], 14f, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
            Text(new Rect(x + 18f * k, y + 64f * k, w, 18f * k), line < talk.Lines.Length - 1 || talk.Offer != null ? "Clique para continuar" : Progress.Data.Tables.Shops.ContainsKey(speaker.displayName) ? "Clique para negociar" : "Clique para fechar", 10.5f, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
        }

        private static void Name(Vector3 world, string text, Color color) => Outlined(world, 3f * K, text, 10f, color);

        // saidas e lojas ficam no lugar; quem passeia sobe a propria placa quando encosta em outra
        private void Signs()
        {
            SignRects.Clear();
            foreach (MapExit exit in MapExit.All) SignOf(exit, exit.label, exit.transform.position + Vector3.up * 1.1f);
            foreach (NpcController npc in NpcController.All) if (npc.wanderRadius <= 0f) NpcSign(npc);
            foreach (NpcController npc in NpcController.All) if (npc.wanderRadius > 0f) NpcSign(npc);
        }

        private void NpcSign(NpcController npc)
        {
            if (!string.IsNullOrEmpty(npc.sign) && npc != speaker) SignOf(npc, npc.sign, npc.transform.position + Vector3.up * (1.95f * CharacterAnimator.Scale));
        }

        private void SignOf(UnityEngine.Object owner, string text, Vector3 world)
        {
            Rect r = SignRect(text, world);
            float lift = LiftOver(r, SignRects, 3f * K);
            if (signLifts.TryGetValue(owner, out float before)) lift = Mathf.MoveTowards(before, lift, 90f * K * Time.unscaledDeltaTime);
            signLifts[owner] = lift;
            r.y -= lift;
            SignRects.Add(r);
            Sign(text, r);
        }

    }
}
