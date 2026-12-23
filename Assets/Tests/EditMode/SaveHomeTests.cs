using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Solverde;
using Solverde.Rules;
using UnityEngine;

/// <summary>Mudanca de nome do jogo: o progresso precisa chegar inteiro na pasta nova, e o antigo fica intacto.</summary>
public class SaveHomeTests
{
    private string root, former, current;

    [SetUp]
    public void Prepare()
    {
        root = Path.Combine(Application.temporaryCachePath, "mudanca_" + System.Guid.NewGuid().ToString("N"));
        former = Path.Combine(root, "Antiga", "Jogo", "progresso.sav");
        current = Path.Combine(root, "Nova", "Jogo", "progresso.sav");
    }

    [TearDown]
    public void Clean() { if (Directory.Exists(root)) Directory.Delete(root, true); }

    private static CharacterSave Veteran(int gold) => new CharacterSave
    {
        classId = "guerreiro", level = 7, exp = 333, gold = gold, hp = 90, weapon = "espada_aco", shield = "broquel", head = "elmo_vigia", armor = "malha", boots = "botas_trilha", charm = "amuleto_presa",
        spent = { new AttributeValue { id = "forca", value = 3 }, new AttributeValue { id = "vigor", value = 2 } },
        items = { new Stack { item = "basalto", count = 12 }, new Stack { item = "pocao", count = 4 }, new Stack { item = "espada_ferro", count = 1 } }
    };

    private static void Write(string path, int gold) => new SaveFile(path).Write(JsonUtility.ToJson(Veteran(gold)));
    private static Dictionary<string, byte[]> Photo(string file) => Directory.GetFiles(Path.GetDirectoryName(file)).ToDictionary(Path.GetFileName, File.ReadAllBytes);
    private static void Untouched(Dictionary<string, byte[]> before, string file) { var now = Photo(file); CollectionAssert.AreEquivalent(before.Keys, now.Keys); foreach (var f in before) CollectionAssert.AreEqual(f.Value, now[f.Key], f.Key); }
    private string Settle(out MoveOutcome outcome) => SaveHome.Settle(current, new[] { former }, out outcome);

    [Test]
    public void ProgressoChegaInteiroEOOriginalNaoMuda()
    {
        Write(former, 500); Write(former, 777);
        File.WriteAllText(former + ".v1", "copia permanente");
        var before = Photo(former);
        Assert.AreEqual(current, Settle(out MoveOutcome outcome));
        Assert.AreEqual(MoveOutcome.Copied, outcome);
        Untouched(before, former);
        Untouched(before, current);
        Assert.AreEqual(LoadOutcome.Loaded, new SaveFile(current).Read(GameData.Load().ParseSave, out CharacterSave save));
        Assert.AreEqual(JsonUtility.ToJson(Veteran(777)), JsonUtility.ToJson(save));
        ICharacterView hero = new LocalAuthority(GameData.Load().Tables, save, () => new Dice(1)).State;
        Assert.AreEqual((7, 333, 777), (hero.Level, hero.Exp, hero.Gold));
        Assert.AreEqual(12, hero.Count("basalto"));
        foreach (string kind in new[] { "weapon", "shield", "head", "armor", "boots", "charm" }) Assert.IsNotNull(hero.Worn(kind), kind);
    }

    [Test]
    public void SegundaAberturaNaoTrazOProgressoVelhoDeVolta()
    {
        Write(former, 500);
        Settle(out _);
        Write(current, 900);
        Assert.AreEqual(current, Settle(out MoveOutcome outcome));
        Assert.AreEqual(MoveOutcome.NotNeeded, outcome);
        new SaveFile(current).Read(GameData.Load().ParseSave, out CharacterSave save);
        Assert.AreEqual(900, save.gold);
        // o arquivo novo some, mas a copia dele e mais recente que o progresso antigo
        Write(current, 950);
        File.Delete(current);
        Settle(out outcome);
        Assert.AreEqual(MoveOutcome.NotNeeded, outcome);
        Assert.AreEqual(LoadOutcome.FromBackup, new SaveFile(current).Read(GameData.Load().ParseSave, out save));
        Assert.AreEqual(900, save.gold);
    }

    [Test]
    public void CopiaInterrompidaRecomeca()
    {
        Write(former, 500); Write(former, 777);
        Directory.CreateDirectory(Path.GetDirectoryName(current));
        File.Copy(former + ".bak", current + ".bak");
        File.WriteAllText(current + ".tmp", "metade");
        Settle(out MoveOutcome outcome);
        Assert.AreEqual(MoveOutcome.Copied, outcome);
        new SaveFile(current).Read(GameData.Load().ParseSave, out CharacterSave save);
        Assert.AreEqual(777, save.gold);
    }

    [Test]
    public void SeNaoDerParaCopiarContinuaNoArquivoAntigo()
    {
        Write(former, 777);
        var before = Photo(former);
        Directory.CreateDirectory(Path.Combine(root, "Nova"));
        File.WriteAllText(Path.Combine(root, "Nova", "Jogo"), "um arquivo no lugar da pasta");
        Assert.AreEqual(former, Settle(out MoveOutcome outcome));
        Assert.AreEqual(MoveOutcome.Failed, outcome);
        Untouched(before, former);
    }

    [Test]
    public void ProgressoAntigoIlegivelAvisaEmVezDeSumir()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(former));
        File.WriteAllText(former, "estragado");
        Settle(out _);
        Assert.AreEqual(LoadOutcome.Unreadable, new SaveFile(current).Read(GameData.Load().ParseSave, out CharacterSave _));
        Assert.AreEqual("estragado", File.ReadAllText(former));
    }

    [Test]
    public void SoOBackupTambemEAproveitado()
    {
        Write(former, 500); Write(former, 777);
        File.Delete(former);
        Settle(out MoveOutcome outcome);
        Assert.AreEqual(MoveOutcome.Copied, outcome);
        Assert.AreEqual(LoadOutcome.FromBackup, new SaveFile(current).Read(GameData.Load().ParseSave, out CharacterSave save));
        Assert.AreEqual(500, save.gold);
    }

    [Test]
    public void SemProgressoAntigoOuNaMesmaPastaNadaAcontece()
    {
        Assert.AreEqual(current, Settle(out MoveOutcome outcome));
        Assert.AreEqual(MoveOutcome.NotNeeded, outcome);
        Assert.IsFalse(Directory.Exists(root));
        Write(current, 500);
        File.Delete(current);
        SaveHome.Settle(current, new[] { current }, out outcome);
        Assert.AreEqual(MoveOutcome.NotNeeded, outcome);
    }
}
