using System;
using System.IO;
using System.Text;

namespace Solverde.Rules
{
    public enum LoadOutcome { New, Loaded, FromBackup, Unreadable }

    /// <summary>
    /// Arquivo de progresso. Grava num temporario e troca de uma vez, guardando a versao anterior em .bak:
    /// uma queda de energia no meio nunca deixa o jogador sem um arquivo inteiro.
    /// Formato: linha de cabecalho "SOLVERDE versao verificacao" e o conteudo em JSON.
    /// </summary>
    public class SaveFile
    {
        public const int Version = 2;
        private const string Magic = "SOLVERDE";
        public string FilePath { get; }
        public string Backup => FilePath + ".bak";

        public SaveFile(string path) => FilePath = path;

        public void Write(string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string temp = FilePath + ".tmp";
            byte[] bytes = new UTF8Encoding(false).GetBytes($"{Magic} {Version} {Checksum(json):x8}\n{json}");
            using (var f = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(bytes, 0, bytes.Length); f.Flush(true); }
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, Backup);
            else File.Move(temp, FilePath);
        }

        /// <summary>
        /// Le o arquivo ou a copia anterior. parse deve lancar excecao ou devolver nulo se o conteudo nao servir.
        /// Um arquivo invalido e guardado com o final .invalido, nunca apagado. Um de versao anterior ganha uma copia
        /// permanente com o final .v1 (ou o numero da versao) antes de ser regravado no formato novo.
        /// </summary>
        public LoadOutcome Read<T>(Func<int, string, T> parse, out T value) where T : class
        {
            value = null;
            bool main = File.Exists(FilePath), spare = File.Exists(Backup);
            if (!main && !spare) return LoadOutcome.New;
            if (main && TryRead(FilePath, parse, out value, out int version)) { KeepOld(FilePath, version); return LoadOutcome.Loaded; }
            if (main) SetAside();
            if (spare && TryRead(Backup, parse, out value, out version)) { KeepOld(Backup, version); return LoadOutcome.FromBackup; }
            return LoadOutcome.Unreadable;
        }

        private void KeepOld(string path, int version)
        {
            string to = FilePath + ".v" + version;
            if (version < Version && !File.Exists(to)) File.Copy(path, to);
        }

        private void SetAside()
        {
            string to = FilePath + "." + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".invalido";
            File.Move(FilePath, to); // sai do caminho para a proxima gravacao nao o transformar em .bak
        }

        private static bool TryRead<T>(string path, Func<int, string, T> parse, out T value, out int version) where T : class
        {
            value = null;
            version = 0;
            try
            {
                string text = File.ReadAllText(path, Encoding.UTF8);
                int cut = text.IndexOf('\n');
                if (cut < 0) return false;
                string[] head = text.Substring(0, cut).Split(' ');
                string json = text.Substring(cut + 1);
                if (head.Length != 3 || head[0] != Magic || !int.TryParse(head[1], out version) || version < 1 || version > Version || head[2] != Checksum(json).ToString("x8")) return false;
                value = parse(version, json);
                return value != null;
            }
            catch (Exception e) when (!(e is OutOfMemoryException)) { return false; }
        }

        /// <summary>FNV-1a: acusa arquivo cortado ou alterado por acidente. Nao e protecao contra trapaca.</summary>
        private static uint Checksum(string s)
        {
            uint h = 2166136261;
            foreach (byte b in Encoding.UTF8.GetBytes(s)) h = unchecked((h ^ b) * 16777619);
            return h;
        }
    }
}
