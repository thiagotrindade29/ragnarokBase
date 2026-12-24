using System.Collections;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Stack = Solverde.Rules.Stack;

/// <summary>Arqueiro na cena real: promocao com a Lira, tiro, falta de flechas, chuva mirada no chao, linha de tiro e bancada. Fotos em Temp/fotos.</summary>
public class ArcherPlayTests
{
    private const string Field = "Campos_do_Sul", City = "Solverde_City", Lira = "Caçadora Lira";
    private FakeInput input;
    private static Combatant Hero => PlayerController.Body;
    private static PlayerController Me => Hero.GetComponent<PlayerController>();
    private static string Look => Hero.GetComponent<SpriteRenderer>().sprite.name;
    private static Windows Panel => Hud.Current.Windows;
    private static Stack S(string item, int count) => new Stack { item = item, count = count };
    private static CharacterSave Archer(int level, params Stack[] items) => new CharacterSave { classId = "arqueiro", level = level, classLevel = level, weapon = "arco_caca", head = "capuz_batedor", armor = "gibao_batedor", gold = 300, items = items.ToList() };

    [SetUp]
    public void Prepare() { TestSession.Begin(); input = new FakeInput(); GameInput.Use(input); Combatant.Dice = new Dice(5); Random.InitState(3); }
    [TearDown]
    public void Restore() { GameInput.Use(null); Combatant.Dice = new Dice(1); TestSession.End(); }

    private IEnumerator Open(string scene, CharacterSave save, params string[] learn)
    {
        new SaveFile(TestSession.SavePath).Write(JsonUtility.ToJson(save));
        Progress.UseFile(TestSession.SavePath);
        foreach (string id in learn) Assert.AreEqual(Refusal.None, Progress.Authority.Learn(id), id);
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
        input.Target = Hero.Position;
    }

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado: " + what);
    }

    private static IEnumerator Photo(string name) { yield return new WaitForEndOfFrame(); System.IO.Directory.CreateDirectory("Temp/fotos"); ScreenCapture.CaptureScreenshot("Temp/fotos/" + name + ".png"); yield return null; }

    private IEnumerator Press(string spot)
    {
        yield return new WaitForEndOfFrame(); yield return null; yield return new WaitForEndOfFrame();
        Vector2? at = Panel.Find(spot);
        Assert.IsTrue(at.HasValue, "botao fora da tela: " + spot);
        input.OnScreen = at; input.ClickDown = true; yield return null; input.ClickDown = false; input.OnScreen = null; yield return null;
    }

    private class Sure : IDice { public float Roll() => 0.5f; }
    private IEnumerator Click(Vector2 world) { input.Target = world; yield return null; input.ClickDown = true; yield return null; input.ClickDown = false; }

    private static IEnumerator Talk(string npc)
    {
        Hud.Current.Open(NpcController.All.First(n => n.displayName == npc), Hero.Position);
        yield return null;
        for (int i = 0; i < 9 && Hud.Current.IsTalking; i++) { Hud.Current.Advance(); yield return null; }
        Assert.IsFalse(Hud.Current.IsTalking);
    }

    /// <summary>Deixa so um monstro da especie e poe o heroi a esta distancia, com o caminho livre.</summary>
    private static MonsterController Lone(string id, float distance)
    {
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        Hero.Mover.Stop();
        foreach (MonsterController m in MonsterController.All.Where(x => x.Data.id == id).ToArray())
        {
            Vector2 at = m.Body.Position;
            Vector2[] free = Enumerable.Range(0, 16).Select(i => at + new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f)) * distance).Where(p => Enumerable.Range(0, 25).All(k => !WorldMap.Current.IsBlocked(Vector2.Lerp(at, p, k / 24f)))).Where(p => CharacterAnimator.Directions.All(d => WorldMap.Current.Sees(p, p + d.normalized * 3f) && !WorldMap.Current.IsBlocked(p + d.normalized * 3f))).ToArray(); // campo aberto em volta do heroi
            if (free.Length == 0) continue;
            foreach (MonsterController o in MonsterController.All.Where(x => x != m).ToArray()) o.gameObject.SetActive(false);
            m.Body.Mover.Stop();
            Hero.transform.position = free[0];
            return m;
        }
        Assert.Fail("sem espaco livre em volta de " + id);
        return null;
    }

    [UnityTest]
    public IEnumerator LiraFazDoAprendizUmArqueiro()
    {
        yield return Open(City, new CharacterSave { classId = "aprendiz", level = 5, classLevel = 10, weapon = "espada_ferro", shield = "broquel", armor = "colete" }, "nocoes", "nocoes", "nocoes", "nocoes", "nocoes", "curativo", "curativo", "curativo", "corpo_mole");
        NpcController who = NpcController.All.First(n => n.displayName == Lira);
        Hero.transform.position = who.transform.position + Vector3.down * 1.4f;
        yield return new WaitForSeconds(0.6f);
        Hud.Current.Open(who, Hero.Position);
        yield return Photo("lira_fala");
        yield return Talk(Lira);
        Assert.IsNotNull(Panel.Offer);
        yield return null;
        yield return Photo("lira_proposta");
        StringAssert.StartsWith("aprendiz_", Look);
        yield return Press("do:accept");
        Assert.AreEqual("arqueiro", Progress.Hero.Class.id);
        yield return null; yield return null;
        StringAssert.StartsWith("arqueiro_idle", Look, "muda de roupa ao aceitar");
        Assert.AreEqual("arco_curto", Progress.Hero.Worn(ItemKind.Weapon).id);
        Assert.AreEqual(200, Progress.Hero.Count("flecha_comum"));
        input.Character = true; yield return null; input.Character = false;
        yield return null;
        yield return Photo("janela_arqueiro");
        input.Skills = true; yield return null; input.Skills = false;
        yield return null;
        yield return Photo("habilidades_arqueiro");
        input.Cancel = true; yield return null; input.Cancel = false;
        yield return Talk(Lira);
        Assert.AreEqual("entalhar", Panel.Offer?.Skill, "agora ela pede o favor");
        yield return null;
        yield return Photo("lira_favor");
        input.Cancel = true; yield return null; input.Cancel = false;
        yield return Talk("Instrutor Ulric");
        Assert.IsNull(Panel.Offer);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator AtiraDeLongeEGastaUmaFlechaPorTiro()
    {
        yield return Open(Field, Archer(9, S("flecha_comum", 25)));
        MonsterController m = Lone("mob_musgorra", 8f);
        yield return null;
        int full = m.Body.Fighter.Hp;
        yield return Click(m.Body.Position + Vector2.up * 0.4f);
        yield return Until(() => Arrows.Current.Flying > 0, 6f, "primeira flecha");
        Vector2 d = m.Body.Position - Hero.Position;
        Assert.That(Ground.Tiles(d.x, d.y), Is.InRange(3.5f, 5.3f), "andou so ate ter alcance");
        Assert.AreEqual(24, Progress.Hero.Count("flecha_comum"));
        Assert.AreEqual(full, m.Body.Fighter.Hp, "o dano so vale quando a flecha chega");
        yield return Photo("tiro");
        yield return Until(() => m.Body.Fighter.Hp < full, 4f, "acertar");
        yield return Photo("tiro_acerto");
        yield return Until(() => m.Body.Dead, 12f, "derrubar");
        Assert.Less(Progress.Hero.Count("flecha_comum"), 24);
        yield return new WaitForSeconds(0.3f);
        yield return Photo("poucas_flechas");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator DesenhoProprioAtiraEmOitoDirecoesESenta()
    {
        yield return Open(Field, Archer(5, S("flecha_comum", 60)), "nocoes");
        MonsterController m = Lone("mob_basatu", 6f);
        Vector2 at = Hero.Position;
        yield return new WaitForSeconds(1f);
        for (int i = 0; i < 8; i++)
        {
            m.Body.Fighter.Heal(999);
            Vector2 way = CharacterAnimator.Directions[i];
            m.transform.position = at + way.normalized * 3f;
            yield return null;
            int left = Progress.Hero.Count("flecha_comum");
            yield return Click(m.Body.Position + Vector2.up * 0.4f);
            yield return Until(() => Progress.Hero.Count("flecha_comum") < left, 4f, "tiro " + i);
            StringAssert.StartsWith("arqueiro_attack", Look);
            yield return Photo("tiro_dir_" + i);
            input.Cancel = true; yield return null; input.Cancel = false;
            yield return Until(() => Look.StartsWith("arqueiro_idle"), 3f, "voltar a parar");
        }
        m.gameObject.SetActive(false);
        input.Sit = true; yield return null; input.Sit = false;
        yield return new WaitForSeconds(0.8f);
        StringAssert.StartsWith("arqueiro_sit", Look);
        yield return Photo("arqueiro_sentado");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator SemFlechasNaoAtaca()
    {
        yield return Open(Field, Archer(9, S("flecha_comum", 1)));
        MonsterController m = Lone("mob_basatu", 4f);
        yield return null;
        yield return Click(m.Body.Position + Vector2.up * 0.4f);
        yield return Until(() => Progress.Hero.Count("flecha_comum") == 0, 4f, "ultima flecha");
        yield return Until(() => Arrows.Current.Flying == 0, 2f, "ela chegar");
        yield return new WaitForSeconds(1.3f);
        Assert.IsNull(Progress.Hero.Arrow);
        Assert.IsFalse(Hero.IsActing);
        int hp = m.Body.Fighter.Hp;
        yield return Click(m.Body.Position + Vector2.up * 0.4f);
        yield return new WaitForSeconds(0.15f);
        yield return Photo("sem_flechas");
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(hp, m.Body.Fighter.Hp);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator DisparoDuploLancaDuasFlechas()
    {
        yield return Open(Field, Archer(10, S("flecha_ferro", 30)), "disparo_duplo", "disparo_duplo", "disparo_duplo", "mira_firme", "mira_firme", "foco");
        MonsterController m = Lone("mob_basatu", 4.5f);
        yield return null;
        input.Target = m.Body.Position + Vector2.up * 0.4f;
        yield return null;
        Me.Use(Progress.Data.Tables.Skills["foco"]);
        yield return Until(() => Hero.Fighter.Effects.Any(e => e.Haste > 0f), 2f, "foco");
        yield return Photo("foco");
        yield return Until(() => !Hero.IsActing, 2f, "terminar o foco");
        input.Target = m.Body.Position + Vector2.up * 0.4f;
        yield return null;
        Me.Use(Progress.Data.Tables.Skills["disparo_duplo"]);
        yield return Until(() => Arrows.Current.Flying == 2, 4f, "duas flechas no ar");
        Assert.AreEqual(29, Progress.Hero.Count("flecha_ferro"), "um disparo gasta uma flecha");
        yield return new WaitForSeconds(0.1f);
        yield return Photo("disparo_duplo");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator SaraivadaMiraNoChaoEmpurraEPodeSerCancelada()
    {
        yield return Open(Field, Archer(10, S("flecha_comum", 40)), "disparo_duplo", "disparo_duplo", "disparo_duplo", "saraivada");
        MonsterController m = Lone("mob_basatu", 3f);
        yield return null;
        SkillDef rain = Progress.Data.Tables.Skills["saraivada"];
        Combatant.Dice = new Sure(); // sem erro por azar: a mira e que esta em prova
        yield return new WaitForSeconds(1f); // a cena termina de clarear
        float energy = Hero.Fighter.Energy;
        input.Target = m.Body.Position;
        Me.Use(rain);
        yield return null;
        Assert.IsTrue(Me.Aiming);
        yield return null;
        yield return Photo("saraivada_mira");
        input.Back = true; yield return null; input.Back = false;
        Assert.IsFalse(Me.Aiming, "botao direito desiste");
        Assert.AreEqual(40, Progress.Hero.Count("flecha_comum"));
        Assert.GreaterOrEqual(Hero.Fighter.Energy, energy);
        Me.Use(rain);
        yield return null;
        yield return Click(Hero.Position + (Hero.Position - m.Body.Position).normalized * 14f);
        Assert.IsTrue(Me.Aiming, "longe demais: continua mirando");
        int hp = m.Body.Fighter.Hp;
        Vector2 before = m.Body.Position;
        yield return Click(before + Vector2.right * 0.4f);
        Assert.IsFalse(Me.Aiming);
        yield return Until(() => Arrows.Current.Flying > 2, 3f, "chuva");
        yield return new WaitForSeconds(0.12f);
        yield return Photo("saraivada");
        yield return Until(() => m.Body.Fighter.Hp < hp, 3f, "acertar a area");
        Assert.AreEqual(37, Progress.Hero.Count("flecha_comum"));
        yield return Until(() => Vector2.Distance(before, m.Body.Position) > 0.5f, 0.4f, "empurrado para fora");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator FlechaPassaSobreAguaMasNaoAtravessaMuro()
    {
        yield return Open(Field, Archer(9));
        string[] rows = WorldMap.Current.Data.collision;
        Vector2 At(int x, int y) => new Vector2((x + 0.5f) * 0.5f, -(y + 0.5f) * 0.5f); // celulas de meio tile, a partir do alto
        int over = 0, wall = 0;
        for (int y = 2; y < rows.Length - 2; y += 3)
            for (int x = 2; x + 9 < rows[y].Length; x++)
            {
                string between = rows[y].Substring(x, 9);
                if (between[0] != '0' || between[8] != '0') continue;
                if (between.Contains('1')) { wall++; Assert.IsFalse(WorldMap.Current.Sees(At(x, y), At(x + 8, y)), $"{x},{y}"); }
                else if (between.Contains('2')) { over++; Assert.IsTrue(WorldMap.Current.Sees(At(x, y), At(x + 8, y)), $"{x},{y}"); }
            }
        Assert.Greater(over, 10); Assert.Greater(wall, 10);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator DornFabricaFlechasNaBancada()
    {
        yield return Open(City, Archer(7, S("folha", 4), S("basalto", 1), S("espinho", 1), S("flecha_comum", 10)));
        yield return new WaitForSeconds(1f); // a cena termina de clarear
        Panel.OpenShop(Progress.Data.Tables.Shops["Ferreiro Dorn"]);
        yield return Press("do:craft");
        yield return null;
        yield return Photo("fabricar");
        yield return Press("craft:flecha_comum");
        Assert.AreEqual(60, Progress.Hero.Count("flecha_comum"));
        yield return Press("craft:flecha_ferro");
        Assert.AreEqual(50, Progress.Hero.Count("flecha_ferro"));
        Assert.IsNull(Panel.Find("craft:flecha_ferro"), "acabou o basalto");
        yield return Press("do:craft");
        Assert.IsNotNull(Panel.Find("ware:espada_ferro"), "volta a loja");
        yield return Press("close");
        Panel.OpenShop(Progress.Data.Tables.Shops["Tarin"]);
        yield return Press("ware:flecha_comum");
        yield return Photo("loja_flechas");
        yield return Press("do:buy5");
        Assert.AreEqual(160, Progress.Hero.Count("flecha_comum"));
        yield return Press("close");
        input.Character = true; yield return null; input.Character = false;
        yield return Press("bag:flecha_ferro");
        Assert.AreEqual("flecha_ferro", Progress.Hero.Arrow.id, "um clique troca a flecha");
        yield return Photo("troca_flecha");
        LogAssert.NoUnexpectedReceived();
    }
}
