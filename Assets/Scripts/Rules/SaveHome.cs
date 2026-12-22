using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Solverde.Rules
{
    public enum MoveOutcome { NotNeeded, Copied, Failed }

    /// <summary>
    /// Encontra o progresso quando o jogo muda de nome e, com ele, de pasta. Copia do lugar antigo para o novo e
    /// confere byte a byte; o original nunca e alterado nem apagado. Se a copia falhar, o jogo continua no arquivo
    /// antigo em vez de comecar um personagem vazio.
    /// </summary>
    public static class SaveHome
    {
        /// <summary>Devolve o caminho que o jogo deve usar. former: caminhos antigos, do mais recente ao mais velho.</summary>
        public static string Settle(string current, IEnumerable<string> former, out MoveOutcome outcome)
        {
            outcome = MoveOutcome.NotNeeded;
            if (File.Exists(current)) return current;
            string old = former.FirstOrDefault(p => !Same(p, current) && (File.Exists(p) || File.Exists(p + ".bak")));
            // um .bak proprio e mais novo que o progresso antigo; igual ao antigo, e uma copia que parou no meio
            if (old == null || File.Exists(current + ".bak") && !Equal(current + ".bak", old + ".bak")) return current;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(current));
                // o arquivo principal vai por ultimo: enquanto ele falta, a copia recomeca na proxima abertura
                foreach (string file in Directory.GetFiles(Path.GetDirectoryName(old), Path.GetFileName(old) + ".*").Where(f => !f.EndsWith(".tmp"))) Copy(file, current + file.Substring(old.Length));
                if (File.Exists(old)) Copy(old, current);
                outcome = MoveOutcome.Copied;
                return current;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                outcome = MoveOutcome.Failed;
                return old;
            }
        }

        private static void Copy(string from, string to)
        {
            if (File.Exists(to)) return;
            string temp = to + ".tmp";
            File.Copy(from, temp, true);
            if (!Equal(from, temp)) throw new IOException("copia diferente do original: " + from);
            File.Move(temp, to);
        }

        private static bool Same(string a, string b) => string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        private static bool Equal(string a, string b) => File.Exists(a) && File.Exists(b) && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
    }
}
