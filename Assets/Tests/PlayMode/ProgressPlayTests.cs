using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Stack = Solverde.Rules.Stack;

/// <summary>Progressao jogada nas cenas reais.</summary>
public class ProgressPlayTests
{
    private class Lucky : IDice { public float Roll() => 0f; }

    private const string Field = "Campos_do_Sul", City = "Solverde_City";
    private FakeInput input;

    private static Combatant Hero => PlayerController.Body;

    [SetUp]
    public void Prepare() { TestSession.Begin(); input = new FakeInput(); GameInput.Use(input); Combatant.Dice = new Lucky(); Random.InitState(7); }

    [TearDown]
    public void Restore() { GameInput.Use(null); Combatant.Dice = new Dice(1); PlayerLook.UsePrevious = false; TestSession.End(); }

    private static IEnumerator Open(string scene) { yield return SceneManager.LoadSceneAsync(scene); yield return null; }

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
        Assert.IsTrue(done(), "tempo esgotado: " + what);
    }

    private static void Calm() { foreach (MonsterArea a in Object.FindObjectsByType<MonsterArea>()) a.enabled = false; }

    [UnityTest]
    public IEnumerator VitoriasDaoExperienciaESubemDeNivel()
    {
        yield return Open(Field);
        Calm();
        Hero.Strike();
        MonsterController[] mobs = MonsterController.All.Where(m => m.Data.id == "mob_brotolho").Take(6).ToArray();
        mobs[0].DefeatedByHero();
        Assert.AreEqual(mobs[0].Data.exp, Progress.Hero.Exp);
        Assert.AreEqual(1, Progress.Hero.Level);
        int hp = Hero.Fighter.Stats.maxHp, attack = Hero.Fighter.Stats.attack;
        foreach (MonsterController m in mobs.Skip(1)) m.DefeatedByHero();
        Assert.AreEqual(2, Progress.Hero.Level);
        Assert.Greater(Hero.Fighter.Stats.maxHp, hp);
        Assert.Greater(Hero.Fighter.Stats.attack, attack);
        Assert.AreEqual(Hero.Fighter.Stats.maxHp, Hero.Fighter.Hp, "subir de nivel cura");
        GameObject column = Hero.transform.Find("Subida de nivel").gameObject;
        Assert.IsTrue(column.activeSelf, "efeito visivel");
        yield return Until(() => !column.activeSelf, 2f, "fim do efeito");
        LogAssert.NoUnexpectedReceived();
    }

    private IEnumerator Click(Vector2 world) { input.Target = world; input.ClickDown = true; yield return null; input.ClickDown = false; }

    [UnityTest]
    public IEnumerator CadaMonstroDeixaSeusItensECliquePega([Values("mob_brotolho", "mob_musgorra", "mob_espinhaco", "mob_basatu", "mob_ramalto")] string id)
    {
        yield return Open(Field);
        Calm();
        MonsterController m = CombatTestExtensions.Pick(id);
        foreach (MonsterController o in MonsterController.All.Where(q => q != m).ToArray()) o.gameObject.SetActive(false);
        Hero.transform.position = m.Body.Position;
        m.DefeatedByHero();
        CollectionAssert.AreEquivalent(m.Data.loot.Select(l => l.item), LootDrop.All.Select(l => l.Item.id));
        yield return Until(() => m == null, 4f, "corpo sumir");
        while (LootDrop.All.Count > 0)
        {
            LootDrop next = LootDrop.All[0];
            int had = Progress.Hero.Count(next.Item.id);
            Assert.IsFalse(WorldMap.Current.IsBlocked(next.Position), "item fora de alcance");
            yield return new WaitForSeconds(0.6f);
            yield return Click(next.Position + Vector2.up * 0.25f);
            string item = next.Item.id;
            yield return Until(() => next == null, 5f, "pegar " + item);
            Assert.AreEqual(had + 1, Progress.Hero.Count(item));
        }
        LogAssert.NoUnexpectedReceived();
    }

    /// <summary>Clica num botao da interface pelo mesmo caminho do mouse.</summary>
    private IEnumerator Press(string spot)
    {
        yield return new WaitForEndOfFrame();
        yield return null;
        yield return new WaitForEndOfFrame();
        Vector2? at = Hud.Current.Windows.Find(spot);
        Assert.IsTrue(at.HasValue, "botao fora da tela: " + spot);
        input.OnScreen = at;
        input.ClickDown = true;
        yield return null;
        input.ClickDown = false;
        input.OnScreen = null;
        yield return null;
    }

    private static void Give(int gold, int level, params string[] items)
    {
        var save = new CharacterSave { classId = "guerreiro", gold = gold, level = level, classLevel = level, weapon = "espada_treino", items = items.Select(i => new Stack { item = i, count = 3 }).ToList() };
        new SaveFile(TestSession.SavePath).Write(JsonUtility.ToJson(save));
        Progress.UseFile(TestSession.SavePath);
    }

    [UnityTest]
    public IEnumerator MochilaEquipaERetiraPelaInterface()
    {
        Give(0, 5, "espada_ferro", "malha", "folha");
        yield return Open(City);
        Vector2 stand = Hero.Position;
        input.Target = stand;
        input.Bag = true; yield return null; input.Bag = false;
        Assert.IsTrue(Hud.Current.Windows.BagOpen);
        int attack = Hero.Fighter.Stats.attack, hp = Hero.Fighter.Stats.maxHp;
        yield return Press("bag:espada_ferro");
        Assert.AreEqual(attack, Hero.Fighter.Stats.attack, "o primeiro clique so seleciona");
        yield return Press("do:wear");
        Assert.AreEqual(attack + 7, Hero.Fighter.Stats.attack);
        yield return Press("bag:malha");
        yield return Press("bag:malha"); // segundo clique no mesmo item
        Assert.AreEqual(hp + 35, Hero.Fighter.Stats.maxHp);
        yield return Press("bag:folha");
        yield return Press("do:discard");
        Assert.AreEqual(3, Progress.Hero.Count("folha"), "descartar pede confirmacao");
        yield return Press("do:discard");
        Assert.AreEqual(0, Progress.Hero.Count("folha"));
        yield return Press("do:sort");
        yield return Press("worn:armor");
        yield return Press("do:off");
        Assert.AreEqual(hp, Hero.Fighter.Stats.maxHp);
        Assert.AreEqual(stand, Hero.Position, "clicar na janela nao pode mover o personagem");
        input.Cancel = true; yield return null; input.Cancel = false;
        Assert.IsFalse(Hud.Current.Windows.Open);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator PocaoCuraPelaTeclaEPelaMochila()
    {
        Give(0, 1, "pocao", "fruta");
        yield return Open(City);
        input.Target = Hero.Position;
        input.Potion = true; yield return null; input.Potion = false;
        Assert.AreEqual(3, Progress.Hero.Count("pocao"), "vida cheia nao gasta pocao");
        Hero.Strike(); Hero.Strike();
        int hp = Hero.Fighter.Hp;
        input.Potion = true; yield return null; input.Potion = false;
        Assert.AreEqual(2, Progress.Hero.Count("pocao"));
        Assert.That(Hero.Fighter.Hp, Is.EqualTo(Mathf.Min(120, hp + 60)));
        yield return new WaitForSeconds(1.1f);
        Hero.Strike();
        hp = Hero.Fighter.Hp;
        yield return Press("quick:bag");
        yield return Press("bag:fruta");
        yield return Press("do:use");
        Assert.AreEqual(2, Progress.Hero.Count("fruta"));
        Assert.That(Hero.Fighter.Hp, Is.InRange(hp + 15, hp + 17));
    }

    [UnityTest]
    public IEnumerator PontosDistribuidosPelaJanelaMudamOCombateEFicamGravados()
    {
        Give(0, 4, "elmo_vigia");
        yield return Open(City);
        Vector2 stand = Hero.Position;
        input.Target = stand;
        input.Character = true; yield return null; input.Character = false;
        Assert.IsTrue(Hud.Current.Windows.CharacterOpen);
        Assert.AreEqual(9, Progress.Hero.Points);
        int attack = Hero.Fighter.Stats.attack, hp = Hero.Fighter.Stats.maxHp;
        float interval = Hero.Fighter.Stats.interval;
        yield return Press("raise:forca");
        yield return Press("raise:forca");
        Assert.AreEqual(attack + 2, Hero.Fighter.Stats.attack, "vale na hora, no corpo que luta");
        yield return Press("raise:vigor");
        Assert.AreEqual(hp + 5, Hero.Fighter.Stats.maxHp);
        yield return Press("raise:agilidade");
        Assert.Less(Hero.Fighter.Stats.interval, interval);
        for (int i = 0; i < 5; i++) yield return Press("raise:sorte");
        Assert.AreEqual(0, Progress.Hero.Points);
        yield return new WaitForEndOfFrame();
        Assert.IsNull(Hud.Current.Windows.Find("raise:forca"), "sem pontos nao ha botao");
        input.Bag = true; yield return null; input.Bag = false;
        yield return Press("bag:elmo_vigia");
        yield return Press("do:wear");
        Assert.AreEqual("elmo_vigia", Progress.Hero.Worn(ItemKind.Head).id);
        Assert.AreEqual(hp + 15, Hero.Fighter.Stats.maxHp);
        Assert.AreEqual(stand, Hero.Position);
        Progress.Save();
        Progress.UseFile(TestSession.SavePath);
        yield return Open(Field);
        Assert.AreEqual(0, Progress.Hero.Points);
        Assert.AreEqual(attack + 2, Hero.Fighter.Stats.attack);
        Assert.AreEqual("elmo_vigia", Progress.Hero.Worn(ItemKind.Head).id);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator EquipamentoAcimaDoNivelERecusadoNaInterface()
    {
        Give(0, 1, "peitoral_alvorecer");
        yield return Open(City);
        yield return Press("quick:bag");
        yield return Press("bag:peitoral_alvorecer");
        yield return Press("do:wear");
        Assert.IsNull(Progress.Hero.Worn(ItemKind.Armor));
        Assert.AreEqual(3, Progress.Hero.Count("peitoral_alvorecer"));
    }

    [UnityTest]
    public IEnumerator GuerreiroTocaTudoNasOitoDirecoesEMostraOEscudo()
    {
        Give(0, 2, "broquel");
        yield return Open(City);
        var sprite = Hero.GetComponent<SpriteRenderer>();
        CharacterAnimator body = Hero.Mover.Animator;
        input.Target = Hero.Position;
        yield return null;
        StringAssert.StartsWith("guerreiro_idle", sprite.sprite.name);
        var idle = new System.Collections.Generic.HashSet<string>();
        foreach (Vector2 d in CharacterAnimator.Directions) { body.Face(d); yield return null; yield return null; idle.Add(sprite.sprite.name); }
        Assert.AreEqual(8, idle.Count, "oito direcoes");
        foreach (CharacterAction a in new[] { CharacterAction.Attack, CharacterAction.Skill, CharacterAction.Hit, CharacterAction.Death })
        {
            body.Play(a);
            yield return Until(() => sprite.sprite.name.StartsWith("guerreiro_" + a.ToString().ToLowerInvariant()), 1f, "animacao " + a);
            yield return Until(() => !body.Busy, 4f, "fim de " + a);
        }
        body.SetMoving(true);
        yield return Until(() => sprite.sprite.name.StartsWith("guerreiro_walk"), 1f, "andar");
        body.SetMoving(false);
        Progress.Wear(Progress.Data.Tables.Items["broquel"]);
        yield return Until(() => sprite.sprite.name.StartsWith("guerreiro_escudo_idle"), 1f, "escudo no sprite");
        yield return Open(Field);
        yield return null;
        StringAssert.StartsWith("guerreiro_escudo", Hero.GetComponent<SpriteRenderer>().sprite.name, "o escudo aparece tambem no outro mapa");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator PersonagemNovoEOGuerreiroEOAnteriorPodeSerRecuperado()
    {
        yield return Open(City);
        yield return null;
        var sprite = Hero.GetComponent<SpriteRenderer>();
        Assert.AreEqual("aprendiz", Progress.Hero.Class.id);
        StringAssert.StartsWith("hero_", sprite.sprite.name, "o Aprendiz ainda usa o protagonista anterior");
        Give(0, 5);
        yield return Open(City);
        yield return null;
        sprite = Hero.GetComponent<SpriteRenderer>();
        StringAssert.StartsWith("guerreiro_", sprite.sprite.name, "Guerreiro");
        int level = Progress.Hero.Level, gold = Progress.Hero.Gold;
        Hero.Mover.Animator.Face(Vector2.left);
        PlayerLook.UsePrevious = true;
        yield return Until(() => sprite.sprite.name.StartsWith("hero_"), 1f, "protagonista anterior");
        Assert.AreEqual(level, Progress.Hero.Level);
        Assert.AreEqual(gold, Progress.Hero.Gold);
        PlayerLook.UsePrevious = false;
        yield return Until(() => sprite.sprite.name.StartsWith("guerreiro_"), 1f, "volta ao Guerreiro");
        LogAssert.NoUnexpectedReceived();
    }

    /// <summary>
    /// Jogador automatico nos Campos do Sul reais: so clica, como uma pessoa. Confere, na cena, o ritmo que a simulacao
    /// de balanceamento supoe. Comeca com a espada de treino e sem nada comprado.
    /// </summary>
    [UnityTest, Timeout(180000)]
    public IEnumerator JogadorAutomaticoChegaAoNivel3SoComOEquipamentoInicial()
    {
        Combatant.Dice = new Dice(5);
        yield return Open(Field);
        input.Target = Hero.Position;
        float start = Time.time, next = 0f, second = 0f;
        int kills = 0;
        var seen = new System.Collections.Generic.HashSet<MonsterController>();
        Time.timeScale = 4f;
        try
        {
            while (Progress.Hero.Level < 3 && Time.time - start < 420f)
            {
                Assert.IsFalse(Hero.Dead, "morreu so com o equipamento inicial");
                Assert.IsTrue(kills > 0 || Time.time - start < 60f, "nenhuma vitoria em um minuto");
                if (Progress.Hero.Level == 2 && second == 0f) second = Time.time;
                while (Progress.Hero.Points > 0) Progress.Raise(Progress.Hero.Points % 2 == 0 ? "vigor" : "forca");
                foreach (MonsterController m in MonsterController.All) if (m.Body.Dead && seen.Add(m)) kills++;
                bool hunted = MonsterController.All.Any(m => !m.Body.Dead && Vector2.Distance(m.Body.Position, Hero.Position) < 3f);
                if (Time.time > next && (hunted || Hero.Fighter.Hp > Hero.Fighter.Stats.maxHp * 0.7f))
                {
                    next = Time.time + 0.6f;
                    LootDrop drop = LootDrop.All.OrderBy(l => Vector2.Distance(l.Position, Hero.Position)).FirstOrDefault();
                    MonsterController prey = MonsterController.All.Where(m => !m.Body.Dead && m.Data.id == "mob_brotolho").OrderBy(m => Vector2.Distance(m.Body.Position, Hero.Position)).FirstOrDefault();
                    if (!hunted && drop != null && Vector2.Distance(drop.Position, Hero.Position) < 6f) yield return Click(drop.Position);
                    else if (prey != null) yield return Click(prey.Body.Position + Vector2.up * 0.4f);
                }
                input.Potion = Hero.Fighter.Hp < Hero.Fighter.Stats.maxHp * 0.35f;
                yield return null;
                input.Potion = false;
            }
        }
        finally { Time.timeScale = 1f; }
        Assert.AreEqual(3, Progress.Hero.Level);
        if (Application.isEditor) File.WriteAllText("Temp/balanceamento_cena.md", $"nivel 1: {second - start:0} s; nivel 2: {Time.time - second:0} s; derrotas: {kills}; moedas: {Progress.Hero.Gold}; itens: {string.Join(", ", Progress.Hero.Items.Select(i => i.item + " x" + i.count))}");
    }

    private IEnumerator Visit(string npc)
    {
        NpcController n = NpcController.All.First(q => q.displayName == npc);
        n.wanderRadius = 0f;
        n.GetComponent<PathMover>().Stop();
        Hero.Mover.MoveTo((Vector2)n.transform.position + Vector2.down * 0.8f);
        Vector2 near = Hero.Mover.Destination;
        Hero.Mover.Stop();
        Hero.transform.position = near;
        yield return new WaitForSeconds(1.2f);
        yield return Click((Vector2)n.transform.position + Vector2.up * 0.6f);
        yield return Until(() => Hud.Current.IsTalking, 4f, "falar com " + npc);
        for (int i = 0; i < n.lines.Length; i++) { input.ClickDown = true; yield return null; input.ClickDown = false; yield return null; }
        Assert.IsTrue(Hud.Current.Windows.Shopping, "loja de " + npc);
    }

    /// <summary>O ciclo inteiro: cacar, vender, comprar, equipar, fechar e continuar.</summary>
    [UnityTest]
    public IEnumerator CacarVenderComprarEquiparEContinuarDepoisDeFechar()
    {
        Give(200, 2, "folha", "nabo");
        yield return Open(City);
        yield return Visit("Ferreiro Dorn");
        Vector2 stand = Hero.Position;
        yield return Press("ware:espada_ferro");
        yield return Press("do:buy");
        Assert.AreEqual(0, Progress.Hero.Count("espada_ferro"), "200 moedas nao bastam");
        yield return Press("bag:folha");
        yield return Press("do:sell");
        Assert.AreEqual(205, Progress.Hero.Gold);
        yield return Press("bag:nabo");
        yield return Press("do:sellall");
        Assert.AreEqual(310, Progress.Hero.Gold);
        yield return Press("ware:espada_ferro");
        yield return Press("do:buy");
        Assert.AreEqual(50, Progress.Hero.Gold);
        Assert.AreEqual(1, Progress.Hero.Count("espada_ferro"));
        Assert.AreEqual(stand, Hero.Position, "a loja nao move o personagem");
        yield return Press("close");
        Assert.IsFalse(Hud.Current.Windows.Open);
        yield return Press("quick:bag");
        yield return Press("bag:espada_ferro");
        yield return Press("do:wear");
        int attack = Hero.Fighter.Stats.attack;
        Progress.Save();
        Progress.UseFile(TestSession.SavePath);
        yield return Open(Field);
        Assert.AreEqual(50, Progress.Hero.Gold);
        Assert.AreEqual("espada_ferro", Progress.Hero.Worn(ItemKind.Weapon).id);
        Assert.AreEqual(2, Progress.Hero.Count("folha"));
        Assert.AreEqual(attack, Hero.Fighter.Stats.attack);
        LogAssert.NoUnexpectedReceived();
    }

    /// <summary>A bancada inteira: refinar, falhar, passar o grau, vender com confirmacao e continuar depois de fechar.</summary>
    [UnityTest]
    public IEnumerator DornRefinaPelaInterface()
    {
        var save = new CharacterSave { classId = "guerreiro", gold = 900, level = 7, classLevel = 7, weapon = "espada_ferro", items = new[] { ("espada_aco", 1), ("basalto", 30), ("nucleo", 2) }.Select(i => new Stack { item = i.Item1, count = i.Item2 }).ToList() };
        new SaveFile(TestSession.SavePath).Write(JsonUtility.ToJson(save));
        Progress.UseFile(TestSession.SavePath);
        yield return Open(City);
        yield return Visit("Ferreiro Dorn");
        Vector2 stand = Hero.Position;
        int attack = Hero.Fighter.Stats.attack;
        yield return Press("do:forge");
        Assert.IsTrue(Hud.Current.Windows.Forging);
        yield return Press("worn:weapon");
        Combatant.Dice = new Fixed(0f);
        yield return Press("do:refine");
        yield return Press("do:refine");
        Assert.AreEqual("espada_ferro+2", Progress.Hero.Worn(ItemKind.Weapon).id);
        Assert.Greater(Hero.Fighter.Stats.attack, attack, "o combate ja usa a peca refinada");
        int gold = Progress.Hero.Gold;
        Combatant.Dice = new Fixed(0.99f);
        yield return Press("do:refine");
        Assert.AreEqual("espada_ferro+2", Progress.Hero.Worn(ItemKind.Weapon).id, "a falha nao quebra nem rebaixa");
        Assert.Less(Progress.Hero.Gold, gold);
        yield return Press("bag:espada_aco");
        yield return Press("do:inherit");
        Assert.AreEqual(1, Progress.Hero.Count("espada_aco+2"));
        Assert.AreEqual("espada_ferro", Progress.Hero.Worn(ItemKind.Weapon).id);
        yield return Press("do:forge");
        Assert.IsFalse(Hud.Current.Windows.Forging);
        yield return Press("bag:espada_aco+2");
        yield return Press("do:sell");
        Assert.AreEqual(1, Progress.Hero.Count("espada_aco+2"), "peca refinada pede confirmacao");
        Assert.AreEqual(stand, Hero.Position, "a bancada nao move o personagem");
        yield return Press("close");
        Progress.Wear(Progress.Data.Tables.Items["espada_aco+2"]);
        attack = Hero.Fighter.Stats.attack;
        Progress.Save();
        Progress.UseFile(TestSession.SavePath);
        yield return Open(Field);
        Assert.AreEqual("espada_aco+2", Progress.Hero.Worn(ItemKind.Weapon).id);
        Assert.AreEqual(attack, Hero.Fighter.Stats.attack);
        LogAssert.NoUnexpectedReceived();
    }

    private class Fixed : IDice { private readonly float value; public Fixed(float v) => value = v; public float Roll() => value; }

    [UnityTest]
    public IEnumerator SoODornTemBancadaDeRefino()
    {
        yield return Open(City);
        yield return Visit("Rurik");
        yield return new WaitForEndOfFrame();
        yield return null;
        yield return new WaitForEndOfFrame();
        Assert.IsNull(Hud.Current.Windows.Find("do:forge"));
    }

    [UnityTest]
    public IEnumerator RurikSoCompraCogumelos()
    {
        Give(0, 1, "folha", "cogumelo");
        yield return Open(City);
        yield return Visit("Rurik");
        yield return Press("bag:folha");
        yield return Press("bag:folha");
        Assert.AreEqual(3, Progress.Hero.Count("folha"));
        Assert.AreEqual(0, Progress.Hero.Gold);
        yield return Press("bag:cogumelo");
        yield return Press("do:sellall");
        Assert.AreEqual(54, Progress.Hero.Gold);
    }

    [UnityTest]
    public IEnumerator ProgressoVoltaDepoisDeFecharEAbrir()
    {
        yield return Open(Field);
        Calm();
        foreach (MonsterController m in MonsterController.All.Where(m => m.Data.id == "mob_brotolho").Take(7).ToArray()) m.DefeatedByHero();
        Hero.Strike();
        int level = Progress.Hero.Level, exp = Progress.Hero.Exp, hp = Hero.Fighter.Hp;
        yield return Until(() => File.Exists(TestSession.SavePath), 4f, "gravacao automatica");
        Progress.Save();
        Progress.UseFile(TestSession.SavePath); // esquece a memoria, como ao reabrir o jogo
        yield return Open(City);
        Assert.AreEqual(level, Progress.Hero.Level);
        Assert.AreEqual(exp, Progress.Hero.Exp);
        Assert.That(Hero.Fighter.Hp, Is.InRange(hp, hp + 5));
        Assert.AreEqual(Progress.Hero.Stats.maxHp, Hero.Fighter.Stats.maxHp);
    }
}
