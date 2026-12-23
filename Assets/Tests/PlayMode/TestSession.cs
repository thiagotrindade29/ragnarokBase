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
        MonsterArea.Forget();
    }

    /// <summary>
    /// Continua na pasta temporaria: a cena ainda roda por alguns quadros e gravaria no arquivo real.
    /// O caminho normal volta sozinho na proxima vez que o jogo comecar.
    /// </summary>
    public static void End() { Progress.UseFile(SavePath); SceneTravel.Reset(); }
}
