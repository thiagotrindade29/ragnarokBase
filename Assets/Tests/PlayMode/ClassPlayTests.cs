using System.Collections;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Stack = Solverde.Rules.Stack;

/// <summary>Do Aprendiz ao Guerreiro na cena real, por cliques e teclas, e o que se ve nos golpes novos. Fotos em Temp/fotos.</summary>
public class ClassPlayTests
{
    private const string Field = "Campos_do_Sul", City = "Solverde_City", Ulric = "Instrutor Ulric";
    private FakeInput input;

    private static Combatant Hero => PlayerController.Body;
    private static Windows Panel => Hud.Current.Windows;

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

    private static CharacterSave Novice(int classLevel) => new CharacterSave { classId = "aprendiz", level = 5, classLevel = classLevel, weapon = "espada_ferro", armor = "colete" };
    private static CharacterSave Warrior(int level) => new CharacterSave { classId = "guerreiro", level = level, classLevel = level, weapon = "espada_ferro", armor = "colete" };

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado: " + what);
    }

    private static IEnumerator Photo(string name) { yield return new WaitForEndOfFrame(); System.IO.Directory.CreateDirectory("Temp/fotos"); ScreenCapture.CaptureScreenshot("Temp/fotos/" + name + ".png"); yield return null; }

    private IEnumerator Cast(int key) { input.Cast = key; yield return null; input.Cast = 0; }

    private IEnumerator Press(string spot)
    {
        yield return new WaitForEndOfFrame(); yield return null; yield return new WaitForEndOfFrame();
        Vector2? at = Panel.Find(spot);
        Assert.IsTrue(at.HasValue, "botao fora da tela: " + spot);
        input.OnScreen = at; input.ClickDown = true; yield return null; input.ClickDown = false; input.OnScreen = null; yield return null;
    }

    /// <summary>Arrasta de um botao a outro; sem destino, solta no meio do mundo.</summary>
    private IEnumerator Drag(string from, string to, string photo = null)
    {
        yield return new WaitForEndOfFrame(); yield return null; yield return new WaitForEndOfFrame();
        input.OnScreen = Panel.Find(from);
        Assert.IsNotNull(input.OnScreen, from);
        input.ClickDown = input.ClickHeld = true; yield return null; input.ClickDown = false;
        input.OnScreen = to == null ? new Vector2(Screen.width * 0.62f, Screen.height * 0.6f) : Panel.Find(to);
        Assert.IsNotNull(input.OnScreen, to);
        yield return null;
        if (photo != null) yield return Photo(photo);
        input.ClickHeld = false; yield return null;
        input.OnScreen = null; yield return null;
    }

    private static MonsterController Lone(string id, float distance)
    {
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        MonsterController m = MonsterController.All.First(x => x.Data.id == id);
        foreach (MonsterController o in MonsterController.All.Where(x => x != m).ToArray()) o.gameObject.SetActive(false);
        Hero.Mover.Stop(); m.Body.Mover.Stop();
        // o heroi vai ate a casa do monstro: longe dela ele desistiria e voltaria
        Vector2 at = m.Body.Position;
        Hero.transform.position = Enumerable.Range(0, 16).Select(i => at + new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f)) * distance).First(p => Enumerable.Range(1, 8).All(k => !WorldMap.Current.IsBlocked(Vector2.Lerp(at, p, k / 8f))));
        return m;
    }

    private static IEnumerator Talk(string npc)
    {
        NpcController who = NpcController.All.First(n => n.displayName == npc);
        Hud.Current.Open(who, Hero.Position);
        yield return null;
        for (int i = 0; i < 9 && Hud.Current.IsTalking; i++) { Hud.Current.Advance(); yield return null; }
        Assert.IsFalse(Hud.Current.IsTalking);
    }

    [UnityTest]
    public IEnumerator UlricSoPromoveNoNivelCertoEAFichaContinua()
    {
        yield return Open(City, Novice(9));
        yield return Talk(Ulric);
        Assert.IsNull(Panel.Offer, "cedo demais: so conversa");
        for (int i = 0; i < 60 && !Progress.Hero.AtMaxClassLevel; i++) Progress.Defeat("mob_basatu");
        Assert.AreEqual(10, Progress.Hero.ClassLevel);
        NpcController who = NpcController.All.First(n => n.displayName == Ulric);
        Hero.transform.position = who.transform.position + Vector3.down * 1.5f;
        yield return new WaitForSeconds(0.6f);
        Hud.Current.Open(who, Hero.Position);
        yield return Photo("ulric_fala");
        yield return Talk(Ulric);
        Assert.IsNull(Panel.Offer, "faltam pontos para gastar");
        input.Skills = true; yield return null; input.Skills = false;
        foreach (string id in new[] { "nocoes", "nocoes", "nocoes", "nocoes", "nocoes", "curativo", "curativo", "curativo", "corpo_mole" }) yield return Press("learn:" + id);
        yield return Press("unlearn:corpo_mole");
        yield return Press("learn:corpo_mole");
        yield return Photo("janela_rascunho");
        Assert.AreEqual(9, Progress.Hero.SkillPoints, "ainda e rascunho");
        yield return Press("do:apply");
        Assert.AreEqual(0, Progress.Hero.SkillPoints);
        yield return Drag("drag:corpo_mole", "bar:4", "arrastando");
        CollectionAssert.AreEqual(new[] { "curativo", "", "", "", "corpo_mole", "", "", "" }, Progress.Hero.Bar);
        yield return Drag("bar:0", "bar:4");
        CollectionAssert.AreEqual(new[] { "corpo_mole", "", "", "", "curativo", "", "", "" }, Progress.Hero.Bar);
        yield return Drag("bar:0", null);
        Assert.AreEqual("", Progress.Hero.Bar[0], "soltar no mundo tira da barra");
        yield return Press("close");
        yield return Talk(Ulric);
        Assert.IsNotNull(Panel.Offer);
        yield return null;
        yield return Photo("ulric_proposta");
        yield return Press("do:accept");
        Assert.AreEqual("guerreiro", Progress.Hero.Class.id);
        Assert.AreEqual(1, Progress.Hero.ClassLevel);
        Assert.AreEqual("espada_ferro", Progress.Hero.Worn(ItemKind.Weapon).id);
        yield return new WaitForSeconds(0.2f);
        yield return Photo("promocao");
        input.Skills = true; yield return null; input.Skills = false;
        yield return null;
        yield return Photo("janela_guerreiro");
        yield return Press("page:aprendiz");
        yield return Photo("janela_aprendiz");
        input.Cancel = true; yield return null; input.Cancel = false;
        yield return Talk(Ulric);
        Assert.IsNull(Panel.Offer, "ja e Guerreiro");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator IaraTrocaOFavorPeloPassoDeMarcha()
    {
        CharacterSave s = Warrior(5);
        s.items.Add(new Stack { item = "musgo", count = 6 }); s.items.Add(new Stack { item = "folha", count = 9 });
        yield return Open(City, s);
        yield return Talk("Iara");
        Assert.IsNotNull(Panel.Offer);
        yield return null;
        yield return Photo("iara_favor");
        yield return Press("do:accept");
        Assert.AreEqual(1, Progress.Hero.Skills.RankOf("marcha"));
        Assert.AreEqual(1, Progress.Hero.Count("folha"));
        Assert.IsTrue(Hud.Current.IsTalking, "ela agradece");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator AprendizSentaCuraEFingeDeCaido()
    {
        yield return Open(Field, Novice(10), "nocoes", "nocoes", "curativo", "corpo_mole");
        MonsterController m = Lone("mob_espinhaco", 7f);
        PlayerController me = Hero.GetComponent<PlayerController>();
        input.Sit = true; yield return null; input.Sit = false;
        yield return new WaitForSeconds(0.4f);
        Assert.IsTrue(me.Seated);
        StringAssert.StartsWith("aprendiz_sit", Hero.GetComponent<SpriteRenderer>().sprite.name, "tem o proprio desenho de sentar");
        yield return Photo("sentado");
        input.Sit = true; yield return null; input.Sit = false;
        yield return null;
        Assert.IsFalse(me.Seated);
        SkillDef[] active = Progress.Hero.Skills.All.Where(k => k.Active && Progress.Hero.Skills.RankOf(k.id) > 0).ToArray();
        Assert.AreEqual(2, active.Length);
        m.Body.Fighter.Strike(Hero.Fighter, new Dice(2), 2f, 1f);
        int hp = Hero.Fighter.Hp;
        me.Use(Progress.Data.Tables.Skills["curativo"]);
        yield return Until(() => Hero.Fighter.Hp > hp, 2f, "curar");
        yield return Photo("curativo");
        yield return new WaitForSeconds(1f);
        Hero.Mover.Stop(); Hero.transform.position = m.Body.Position + Vector2.down * 1.1f;
        yield return Until(() => m.State == MonsterState.Attack, 3f, "monstro atacar");
        me.Use(Progress.Data.Tables.Skills["corpo_mole"]);
        yield return Until(() => Hero.Hidden, 2f, "fingir");
        yield return Until(() => m.State != MonsterState.Attack && m.State != MonsterState.Chase, 3f, "monstro desistir");
        yield return Photo("fingindo");
        int left = Hero.Fighter.Hp;
        yield return new WaitForSeconds(1.5f);
        Assert.GreaterOrEqual(Hero.Fighter.Hp, left, "ninguem mais bate");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator GuerreiroSentaComEscudoESemEle()
    {
        CharacterSave save = Warrior(10);
        save.shield = "broquel";
        yield return Open(Field, save, "nocoes");
        Lone("mob_espinhaco", 7f);
        PlayerController me = Hero.GetComponent<PlayerController>();
        SpriteRenderer body = Hero.GetComponent<SpriteRenderer>();
        input.Sit = true; yield return null; input.Sit = false;
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(me.Seated);
        StringAssert.StartsWith("guerreiro_escudo_sit", body.sprite.name, "sentado com o escudo");
        yield return Photo("guerreiro_sentado");
        Progress.TakeOff("shield");
        yield return Until(() => body.sprite.name.StartsWith("guerreiro_sit"), 1f, "tirar o escudo sem levantar");
        Assert.IsTrue(me.Seated);
        input.Sit = true; yield return null; input.Sit = false;
        yield return Until(() => body.sprite.name.StartsWith("guerreiro_idle"), 1f, "levantar");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator GolpesTemPesoSemMexerNaPosicao()
    {
        yield return Open(Field, Warrior(15), Enumerable.Repeat("talho", 10).Concat(new[] { "afronta", "afronta" }).ToArray());
        MonsterController m = Lone("mob_musgorra", 1f);
        SpriteRenderer body = Hero.GetComponent<SpriteRenderer>();
        Hero.Fighter.Retune(Hero.Fighter.Stats);
        float far = 0f; bool flashed = false;
        PlayerController me = Hero.GetComponent<PlayerController>();
        input.Target = m.Body.Position + Vector2.up * 0.3f;
        yield return null;
        me.Use(Progress.Data.Tables.Skills["afronta"]);
        yield return Until(() => m.Body.Fighter.Effects.Any(e => e.Sunder > 0f), 3f, "afronta");
        yield return new WaitForSeconds(0.12f);
        yield return Photo("afronta");
        yield return new WaitForSeconds(0.6f);
        int hp = m.Body.Fighter.Hp;
        Vector2 stand = Hero.Position;
        me.Use(Progress.Data.Tables.Skills["talho"]);
        for (float t = 0f; t < 3f && m.Body.Fighter.Hp == hp; t += Time.deltaTime) { if (!Hero.IsActing) stand = Hero.Position; far = Mathf.Max(far, Hero.Jolt.Offset.magnitude); yield return null; }
        for (int i = 0; i < 4; i++) { Transform w = m.transform.Find("Clarao"); flashed |= w != null && w.GetComponent<SpriteRenderer>().enabled; if (i == 1) yield return Photo("talho"); else yield return null; }
        Assert.Less(m.Body.Fighter.Hp, hp);
        Assert.That(far, Is.InRange(0.12f, 0.3f), "o corpo avanca so na aparencia");
        Assert.IsTrue(flashed, "clarao branco no atingido");
        yield return Until(() => Hero.Jolt.Offset == Vector2.zero, 1f, "o corpo voltar");
        yield return null;
        Assert.AreEqual(stand.x, Hero.Position.x, 0.001f); Assert.AreEqual(stand.y, Hero.Position.y, 0.001f);
        Assert.IsFalse(body.forceRenderingOff, "o corpo de verdade volta a aparecer");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator FibraMostraContornoEEstrelasMarcamOAtordoado()
    {
        yield return Open(Field, Warrior(12), "talho", "talho", "guarda", "guarda", "fibra", "fibra");
        MonsterController m = Lone("mob_musgorra", 2.2f);
        m.Body.Fighter.Apply(new Effect("talho", 5f, false));
        Assert.IsTrue(m.Body.Fighter.Stunned);
        yield return null;
        Hero.GetComponent<PlayerController>().Use(Progress.Data.Tables.Skills["fibra"]);
        yield return Until(() => Hero.Fighter.Steady, 2f, "fibra");
        yield return null; yield return null;
        Assert.IsTrue(Hero.transform.Find("Contorno").GetComponent<SpriteRenderer>().enabled);
        yield return Photo("fibra");
        yield return new WaitForSeconds(0.7f);
        input.Target = Hero.Position + Vector2.down * 3f; input.ClickDown = true; yield return null; input.ClickDown = false;
        yield return new WaitForSeconds(0.35f);
        yield return Photo("fibra_andando");
        LogAssert.NoUnexpectedReceived();
    }
}
