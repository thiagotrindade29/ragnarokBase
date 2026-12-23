using System.Collections;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Habilidades usadas de verdade nos Campos do Sul, por tecla.</summary>
public class SkillPlayTests
{
    private const string Field = "Campos_do_Sul", City = "Solverde_City";
    private FakeInput input;

    private static Combatant Hero => PlayerController.Body;

    [SetUp]
    public void Prepare() { TestSession.Begin(); input = new FakeInput(); GameInput.Use(input); Combatant.Dice = new Dice(5); Random.InitState(3); }

    [TearDown]
    public void Restore() { GameInput.Use(null); Combatant.Dice = new Dice(1); TestSession.End(); }

    private IEnumerator Open(string scene, int level, string shield, params string[] learn)
    {
        new SaveFile(TestSession.SavePath).Write(JsonUtility.ToJson(new CharacterSave { classId = "guerreiro", level = level, classLevel = level, weapon = "espada_ferro", armor = "colete", shield = shield }));
        Progress.UseFile(TestSession.SavePath);
        foreach (string id in learn) Assert.AreEqual(Refusal.None, Progress.Authority.Learn(id), id);
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
    }

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado: " + what);
    }

    private IEnumerator Press(int key) { input.Cast = key; yield return null; input.Cast = 0; }
    /// <summary>Aperta a tecla do atalho em que a habilidade esta.</summary>
    private IEnumerator Press(string skill) { int at = Progress.Hero.Bar.ToList().IndexOf(skill); Assert.GreaterOrEqual(at, 0, skill); return Press(at + 1); }

    /// <summary>Deixa so estes monstros, parados, em volta do heroi.</summary>
    private static MonsterController[] Around(string id, int count, float distance)
    {
        foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false;
        MonsterController[] mine = MonsterController.All.Where(m => m.Data.id == id).Take(count).ToArray();
        Assert.AreEqual(count, mine.Length);
        foreach (MonsterController o in MonsterController.All.Except(mine).ToArray()) o.gameObject.SetActive(false);
        Hero.Mover.Stop();
        for (int i = 0; i < count; i++)
        {
            float angle = i * 2f * Mathf.PI / count;
            mine[i].Body.Mover.Stop();
            mine[i].transform.position = Hero.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        }
        return mine;
    }

    private static bool Showing(string use) { Transform t = Hero.transform.Find("Efeito " + use); return t != null && t.gameObject.activeSelf; }

    [UnityTest]
    public IEnumerator TalhoAndaAteOAlvoEAcertaMaisForte()
    {
        yield return Open(Field, 6, null, "talho");
        MonsterController m = Around("mob_musgorra", 1, 3f)[0];
        yield return null;
        input.Target = m.Body.Position + Vector2.up * 0.3f;
        int power = 0; int hits = 0;
        void Count(Combatant who, HitResult hit) { if (who == m.Body && hits++ == 0) power = hit.Damage; }
        Combatant.AnyStruck += Count;
        try
        {
            yield return null;
            yield return Press(1);
            yield return Until(() => hits > 0, 5f, "impacto do Talho");
            Assert.IsTrue(Showing(SkillUse.Strike), "rastro visivel");
        }
        finally { Combatant.AnyStruck -= Count; }
        Assert.Greater(Hero.Fighter.Resting("talho"), 0f);
        Assert.Less(Hero.Fighter.Energy, Hero.Fighter.Stats.maxEnergy);
        Stats a = Hero.Fighter.Stats, b = m.Body.Fighter.Stats;
        Assert.GreaterOrEqual(power, CombatRules.Damage(a, b, false, 0f, Progress.Data.Tables.Skills["talho"].ranks[0].power), "dano da habilidade, nao o do golpe comum");
        int before = m.Body.Fighter.Hp;
        yield return Until(() => m.Body.Dead || m.Body.Fighter.Hp < before, 4f, "segue com golpes comuns");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator GiroAcertaTodosEmVolta()
    {
        yield return Open(Field, 6, null, "talho", "talho", "giro");
        MonsterController[] mobs = Around("mob_brotolho", 3, 1.1f);
        MonsterController far = mobs[2];
        far.transform.position = Hero.Position + Vector2.left * 4.5f;
        var struck = new System.Collections.Generic.HashSet<Combatant>();
        void Count(Combatant who, HitResult hit) => struck.Add(who);
        Combatant.AnyStruck += Count;
        try { yield return Press(2); yield return Until(() => struck.Count >= 2, 2f, "dois atingidos"); }
        finally { Combatant.AnyStruck -= Count; }
        Assert.IsTrue(Showing(SkillUse.Spin));
        CollectionAssert.IsSubsetOf(new[] { mobs[0].Body, mobs[1].Body }, struck);
        CollectionAssert.DoesNotContain(struck, far.Body);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator GuardaProtegeMostraOEscudoEAcabaSemEle()
    {
        yield return Open(Field, 6, "broquel", "guarda");
        Around("mob_brotolho", 1, 8f);
        yield return Press("guarda");
        yield return Until(() => Hero.Fighter.Effects.Count == 1, 2f, "postura ativa");
        yield return null;
        Assert.IsTrue(Showing(SkillUse.Stance));
        Progress.TakeOff(ItemKind.Shield);
        yield return null; yield return null;
        Assert.AreEqual(0, Hero.Fighter.Effects.Count, "sem escudo nao ha guarda");
        Assert.IsFalse(Showing(SkillUse.Stance));
        yield return Press("guarda");
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(0, Hero.Fighter.Effects.Count);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator BradoChamaEEnfraqueceQuemEstaPerto()
    {
        yield return Open(Field, 7, "broquel", "guarda", "brado");
        // o heroi vai ate a casa do primeiro: longe dela o monstro desistiria e voltaria
        MonsterController home = MonsterController.All.First(m => m.Data.id == "mob_musgorra");
        Vector2 at = home.Body.Position;
        Vector2 free = Enumerable.Range(0, 16).Select(i => at + new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f)) * 3f).First(p => Enumerable.Range(1, 8).All(k => !WorldMap.Current.IsBlocked(Vector2.Lerp(at, p, k / 8f))));
        Hero.transform.position = free;
        MonsterController[] mobs = Around("mob_musgorra", 2, 3.2f);
        home.transform.position = at;
        yield return Press("brado");
        yield return Until(() => mobs.All(m => m.Body.Fighter.Effects.Any(e => e.Weaken > 0f)), 2f, "enfraquecidos");
        Assert.IsTrue(Showing(SkillUse.Shout));
        yield return Until(() => Vector2.Distance(home.Body.Position, Hero.Position) < 1.6f, 6f, "veio para cima do heroi");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator PedidosImpossiveisSoAvisam()
    {
        yield return Open(Field, 6, null, "talho", "guarda");
        Around("mob_brotolho", 1, 8f);
        input.Target = Hero.Position + Vector2.up * 3f;
        yield return null;
        for (int key = 1; key <= 4; key++) yield return Press(key); // sem alvo, sem escudo e dois atalhos vazios
        foreach (string id in new[] { "giro", "brado" }) { Hero.GetComponent<PlayerController>().Use(Progress.Data.Tables.Skills[id]); yield return null; } // nao aprendidas
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(Hero.Fighter.Stats.maxEnergy, Hero.Fighter.Energy);
        Assert.IsFalse(Hero.IsActing);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator EnergiaEHabilidadesAtravessamOMapaEAJanelaEnsina()
    {
        yield return Open(Field, 6, null, "talho", "talho", "giro");
        Around("mob_brotolho", 1, 8f);
        yield return Press(2);
        yield return Until(() => Hero.Fighter.Energy < Hero.Fighter.Stats.maxEnergy - 5, 2f, "gastar energia");
        yield return new WaitForSeconds(0.8f);
        float left = Hero.Fighter.Energy;
        SceneTravel.Go(City, new Vector2(800, 800), 0, Hero.Fighter.Hp);
        yield return Until(() => SceneManager.GetActiveScene().name == City && Hero != null && !SceneTravel.Busy, 10f, "chegar na cidade");
        Assert.AreEqual(left, Hero.Fighter.Energy, 3f);
        Assert.AreEqual(1, Progress.Hero.Skills.RankOf("giro"));
        int points = Progress.Hero.SkillPoints;
        input.Skills = true; yield return null; input.Skills = false;
        yield return null; yield return null;
        Windows w = Hud.Current.Windows;
        Assert.IsTrue(w.SkillsOpen);
        Vector2? button = w.Find("learn:talho");
        Assert.IsNotNull(button, "botao de subir grau");
        input.OnScreen = button;
        input.ClickDown = true; yield return null; input.ClickDown = false;
        yield return new WaitForEndOfFrame(); yield return null;
        Assert.AreEqual(2, Progress.Hero.Skills.RankOf("talho"), "ainda e rascunho");
        input.OnScreen = w.Find("do:apply");
        input.ClickDown = true; yield return null; input.ClickDown = false;
        yield return null;
        Assert.AreEqual(3, Progress.Hero.Skills.RankOf("talho"));
        Assert.AreEqual(points - 1, Progress.Hero.SkillPoints);
        LogAssert.NoUnexpectedReceived();
    }
}
