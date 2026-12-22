using System.IO;
using Solverde;
using UnityEngine;

/// <summary>Personagem novo numa pasta temporaria: os testes nunca tocam no progresso real do jogador.</summary>
public static class TestSession
{
    public static string Folder => Path.Combine(Application.temporaryCachePath, "testes_jogo");
    public static string SavePath => Path.Combine(Folder, "progresso.sav");

    public static void Begin()
    {
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        Progress.UseFile(SavePath);
        SceneTravel.Reset();
    }

    public static void End() { Progress.UseFile(Progress.DefaultPath); SceneTravel.Reset(); }
}
