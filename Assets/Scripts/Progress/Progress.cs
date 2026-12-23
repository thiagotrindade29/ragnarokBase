using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>
    /// Sessao do jogador: liga a cena a autoridade do progresso e cuida da gravacao.
    /// Toda mudanca passa por um pedido a <see cref="Authority"/>.
    /// </summary>
    public static class Progress
    {
        private const float SaveInterval = 2f, HealthInterval = 30f;

        private static GameData data;
        private static LocalAuthority local;
        private static SaveFile file;
        private static float sinceSave;
        private static bool dirty;

        public static event Action LeveledUp;
        /// <summary>Subiu so o nivel de classe; ou trocou de classe.</summary>
        public static event Action ClassLeveledUp, Promoted;
        /// <summary>A classe que vem depois da atual, ou nulo.</summary>
        public static ClassDef NextClass => Data.Tables.Classes.Values.FirstOrDefault(c => c.from == Hero.Class.id);
        /// <summary>Avisos para o jogador, lidos pela interface.</summary>
        public static Queue<string> Notices { get; } = new Queue<string>();

        public static GameData Data => data ??= GameData.Load();
        public static IProgressAuthority Authority { get { if (local == null) Load(); return local; } }
        public static ICharacterView Hero => Authority.State;
        /// <summary>Vida levada entre mapas e sessoes; -1 = cheia.</summary>
        public static int Hp { get; private set; } = -1;
        /// <summary>Energia levada do mesmo jeito; -1 = cheia.</summary>
        public static float Energy { get; private set; } = -1f;
        /// <summary>Pastas "empresa/produto" que o jogo ja usou. Ao mudar o nome do jogo, acrescente aqui o anterior.</summary>
        private static readonly string[] FormerHomes = { "Solverde/Solverde" };

        /// <summary>Arquivo do jogador. "-progresso caminho" na linha de comando usa outro arquivo.</summary>
        public static string DefaultPath
        {
            get
            {
                string[] args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-progresso");
                return i >= 0 && i + 1 < args.Length ? Path.GetFullPath(args[i + 1]) : Path.Combine(Application.persistentDataPath, Application.isEditor ? "progresso_editor.sav" : "progresso.sav");
            }
        }

        // o projeto entra em Play sem recarregar o dominio: os estaticos precisam ser zerados aqui
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart()
        {
            data = null;
            UseFile(FindSave(out MoveOutcome moved));
            if (moved == MoveOutcome.Copied) Notices.Enqueue("Seu progresso veio da pasta antiga do jogo. O original continua lá.");
            if (moved == MoveOutcome.Failed) Notices.Enqueue("Não foi possível copiar o progresso antigo. O jogo continua usando o arquivo original.");
            Application.quitting -= Save;
            Application.quitting += Save;
        }

        private static string FindSave(out MoveOutcome moved)
        {
            moved = MoveOutcome.NotNeeded;
            string path = DefaultPath, home = Path.GetFullPath(Application.persistentDataPath);
            if (!string.Equals(Path.GetDirectoryName(path), home, StringComparison.OrdinalIgnoreCase)) return path; // escolhido na linha de comando
            string root = Path.GetDirectoryName(Path.GetDirectoryName(home));
            return SaveHome.Settle(path, Array.ConvertAll(FormerHomes, f => Path.Combine(root, f, Path.GetFileName(path))), out moved);
        }

        /// <summary>Troca o arquivo e esquece o que estava na memoria. Testes usam uma pasta temporaria.</summary>
        public static void UseFile(string path) { file = new SaveFile(path); local = null; Hp = -1; Energy = -1f; dirty = false; sinceSave = 0f; Notices.Clear(); }

        private static void Load()
        {
            LoadOutcome outcome = file.Read(Data.ParseSave, out CharacterSave save);
            if (outcome == LoadOutcome.FromBackup) Notices.Enqueue("O progresso foi recuperado da cópia anterior.");
            if (outcome == LoadOutcome.Unreadable) Notices.Enqueue("O progresso gravado não pôde ser lido. O arquivo foi guardado.");
            save ??= Data.NewCharacter();
            Hp = save.hp;
            Energy = save.energy;
            local = new LocalAuthority(Data.Tables, save, () => Combatant.Dice);
        }

        /// <summary>Chamado a cada quadro pelo jogador: grava logo depois de mudancas e de tempos em tempos.</summary>
        public static void Tick(float seconds)
        {
            sinceSave += seconds;
            if (dirty && sinceSave >= SaveInterval || sinceSave >= HealthInterval) Save();
        }

        public static void Save()
        {
            if (local == null) return;
            Combatant body = PlayerController.Body;
            if (body != null) { Hp = body.Dead ? -1 : body.Fighter.Hp; Energy = body.Dead ? -1f : body.Fighter.Energy; }
            Write();
        }

        /// <summary>Grava ao trocar de mapa, com a vida que vai chegar do outro lado.</summary>
        public static void SaveForTravel(int hp) { Hp = hp; Energy = hp < 0 ? -1f : PlayerController.Body.Fighter.Energy; Write(); }

        private static void Write()
        {
            dirty = false;
            sinceSave = 0f;
            try { file.Write(JsonUtility.ToJson(local.Snapshot(Hp, Energy))); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                dirty = true;
                Debug.LogWarning("Progresso nao gravado: " + e.Message);
                Notices.Enqueue("Não foi possível gravar o progresso. Nova tentativa em instantes.");
            }
        }

        /// <summary>Vitoria sobre um monstro. Devolve o que caiu no chao.</summary>
        public static Reward Defeat(string monsterId)
        {
            Reward reward = Authority.Defeat(monsterId);
            dirty = true;
            if (reward.levels > 0)
            {
                Retune();
                PlayerController.Body.Fighter.Restore();
                Notices.Enqueue($"Você chegou ao nível {Hero.Level}! Pontos de atributo livres: {Hero.Points}.");
            }
            if (reward.classLevels > 0)
            {
                Retune();
                Notices.Enqueue($"{Hero.Class.name} nível {Hero.ClassLevel}! Pontos de habilidade livres: {Hero.SkillPoints}.");
                ClassDef next = NextClass;
                if (Hero.AtMaxClassLevel && next != null) Notices.Enqueue($"Último nível de {Hero.Class.name}! Use seus pontos de habilidade (K) e procure o {next.trainer} na praça de Solverde.");
            }
            if (reward.levels > 0) LeveledUp?.Invoke();
            else if (reward.classLevels > 0) ClassLeveledUp?.Invoke();
            return reward;
        }

        public static bool PickUp(int dropId, Item item)
        {
            if (!Accepted(Authority.PickUp(dropId))) return false;
            Notices.Enqueue("Você pegou " + item.name + ".");
            return true;
        }

        public static void Buy(Shop shop, Item item, int count) { if (Accepted(Authority.Buy(shop.npc, item.id, count))) Notices.Enqueue($"Comprou {count} x {item.name} por {item.price * count}."); }
        public static void Sell(Shop shop, Item item, int count) { if (Accepted(Authority.Sell(shop.npc, item.id, count))) Notices.Enqueue($"Vendeu {count} x {item.name} por {shop.Offer(item) * count}."); }

        /// <summary>Tenta refinar com quem faz o servico. Grava logo, para o resultado valer mesmo se o jogo fechar.</summary>
        public static RefineResult Refine(Item piece, bool wearing)
        {
            RefineResult r = Authority.Refine(Data.Tables.Refining.npc, piece.id, wearing);
            if (!Accepted(r.refusal)) return r;
            sinceSave = SaveInterval;
            if (wearing) Retune();
            Notices.Enqueue(r.success ? $"O Dorn refinou: {Data.Tables.Items[r.item].name}!" : $"O refino falhou. {piece.name} continua inteira.");
            return r;
        }

        public static bool Inherit(Item from, bool fromWorn, Item to, bool toWorn)
        {
            if (!Accepted(Authority.Inherit(Data.Tables.Refining.npc, from.id, fromWorn, to.id, toWorn))) return false;
            sinceSave = SaveInterval;
            Retune();
            Notices.Enqueue($"O grau +{from.Grade} passou para {Data.Tables.Items[to.Origin].name}.");
            return true;
        }

        public static void Discard(Item item, int count) { if (Accepted(Authority.Discard(item.id, count))) Notices.Enqueue($"Descartou {count} x {item.name}."); }
        public static void SortBag() { Authority.SortBag(); dirty = true; }

        public static void Wear(Item item) { if (Accepted(Authority.Wear(item.id))) { Retune(); Notices.Enqueue("Você equipou " + item.name + "."); } }
        public static void Raise(string attribute) { if (Accepted(Authority.Raise(attribute))) Retune(); }
        /// <summary>Aplica de uma vez os graus escolhidos na janela de habilidades.</summary>
        public static bool Learn(string[] skills)
        {
            string[] fresh = skills.Distinct().Where(id => Hero.Skills.RankOf(id) == 0).ToArray();
            if (!Accepted(Authority.Learn(skills))) return false;
            sinceSave = SaveInterval;
            Retune();
            foreach (string id in skills.Distinct())
            {
                string name = Data.Tables.Skills[id].name;
                Notices.Enqueue(fresh.Contains(id) ? "Você aprendeu " + name + "." : $"{name} subiu para o grau {Hero.Skills.RankOf(id)}.");
            }
            return true;
        }

        public static void Arrange(int slot, string skill) => Accepted(Authority.Arrange(slot, skill));
        /// <summary>Habilidade no atalho, de 0 a 7; nulo = vazio.</summary>
        public static SkillDef InBar(int slot) => slot >= 0 && slot < Hero.Bar.Count && Hero.Bar[slot] != "" ? Data.Tables.Skills[Hero.Bar[slot]] : null;

        public static void Promote(ClassDef to)
        {
            if (!Accepted(Authority.Promote(to.trainer, to.id))) return;
            sinceSave = SaveInterval;
            Retune();
            PlayerController.Body.Fighter.Restore();
            Notices.Enqueue($"Você agora é {to.name}! O nível de classe recomeça em 1; tudo o que você sabe continua.");
            Promoted?.Invoke();
        }

        public static void DoFavor(SkillDef skill)
        {
            if (!Accepted(Authority.DoFavor(skill.favor.npc, skill.id))) return;
            sinceSave = SaveInterval;
            Retune();
            Notices.Enqueue("Você aprendeu " + skill.name + ".");
        }

        public static void TakeOff(string kind) { if (Accepted(Authority.TakeOff(kind))) Retune(); }

        /// <summary>A pocao mais fraca que cobre a vida perdida; se nenhuma cobre, a mais forte.</summary>
        public static Item BestPotion()
        {
            Fighter f = PlayerController.Body.Fighter;
            int missing = f.Stats.maxHp - f.Hp;
            Item best = null;
            foreach (Stack s in Hero.Items)
            {
                Item i = Data.Tables.Items[s.item];
                if (i.kind != ItemKind.Potion) continue;
                if (best == null || (best.heal < missing ? i.heal > best.heal : i.heal >= missing && i.heal < best.heal)) best = i;
            }
            return best;
        }

        public static void Drink() { Item potion = BestPotion(); if (potion != null) Drink(potion); else Notices.Enqueue("Você não tem poções."); }

        public static void Drink(Item potion)
        {
            Combatant body = PlayerController.Body;
            if (!body.Fighter.CanHeal) { if (body.Fighter.Hp >= body.Fighter.Stats.maxHp) Notices.Enqueue("Sua vida já está cheia."); return; } // nao gasta a pocao a toa
            if (!Accepted(Authority.Consume(potion.id, out int healing))) return;
            Hud.Current.Float(body.Position + Vector2.up * body.Height, "+" + body.Fighter.Heal(healing), new Color32(150, 232, 120, 255), 16f);
        }

        /// <summary>Marca para gravar quando o pedido foi aceito; senao avisa o motivo.</summary>
        private static bool Accepted(Refusal answer)
        {
            if (answer == Refusal.None) { dirty = true; return true; }
            Notices.Enqueue(Explain(answer));
            return false;
        }

        /// <summary>Motivo de uma recusa, para mostrar ao jogador.</summary>
        public static string Explain(Refusal r)
        {
            switch (r)
            {
                case Refusal.BagFull: return "Não cabe na mochila.";
                case Refusal.LevelTooLow: return "Seu nível ainda é baixo para isso.";
                case Refusal.WrongClass: return "Sua classe não usa esse equipamento.";
                case Refusal.NoPoints: return "Pontos de atributo insuficientes.";
                case Refusal.NoSkillPoints: return "Pontos de habilidade insuficientes.";
                case Refusal.SkillNotLearned: return "Você ainda não aprendeu essa habilidade.";
                case Refusal.NeedsSkill: return "Falta aprender outra habilidade antes.";
                case Refusal.SkillAtMax: return "Essa habilidade já está no grau máximo.";
                case Refusal.NeedsShield: return "Equipe um escudo para usar essa habilidade.";
                case Refusal.SkillResting: return "Essa habilidade ainda está recarregando.";
                case Refusal.NoEnergy: return "Energia insuficiente.";
                case Refusal.NotEnoughGold: return "Moedas insuficientes.";
                case Refusal.ShopRefuses: return "Este comerciante não faz esse negócio.";
                case Refusal.NotRefinable: return "Essa peça não pode ser refinada.";
                case Refusal.RefineAtMax: return "Essa peça já está no grau máximo.";
                case Refusal.NoMaterial: return "Faltam materiais.";
                case Refusal.NeedsFavor: return "Essa habilidade se aprende ajudando alguém.";
                case Refusal.PointsLeft: return "Use todos os pontos de habilidade antes (K).";
                case Refusal.ClassLevelTooLow: return "Seu nível de classe ainda é baixo para isso.";
                case Refusal.NotOwned: return "Você não tem esse item.";
                case Refusal.UnknownDrop: return "O item não está mais aqui.";
                default: return "Não é possível usar esse item.";
            }
        }

        /// <summary>Leva ao corpo o que mudou no personagem. Uma postura que perdeu a peca exigida acaba.</summary>
        private static void Retune()
        {
            Fighter body = PlayerController.Body.Fighter;
            body.Retune(Hero.Stats);
            foreach (SkillDef s in Hero.Skills.All) if (s.use == SkillUse.Stance && Hero.CanUse(s) != Refusal.None) body.End(s.id);
        }
    }
}
