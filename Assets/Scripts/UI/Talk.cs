using System.Linq;
using Solverde.Rules;
using System;

namespace Solverde
{
    /// <summary>Um pedido com um botao: a troca de classe ou a entrega de um favor.</summary>
    public class Proposal
    {
        public string Title, Button, Skill;
        public string[] Text;
        /// <summary>O que entregar; nulo se nao custa nada.</summary>
        public Stack[] Needs;
        /// <summary>None = o botao aparece.</summary>
        public Func<Refusal> Allowed;
        public Action Accept;
    }

    /// <summary>O que um morador diz agora. As falas do mapa valem ate ele ter algo a tratar com o jogador.</summary>
    public class Talk
    {
        public string[] Lines;
        public Proposal Offer;

        public static Talk With(NpcController npc)
        {
            GameTables tables = Progress.Data.Tables;
            ICharacterView hero = Progress.Hero;
            ClassDef taught = tables.Classes.Values.FirstOrDefault(c => c.trainer == npc.displayName);
            if (taught != null)
            {
                Refusal no = hero.CanPromote(taught);
                if (no == Refusal.WrongClass) return new Talk { Lines = taught.done };
                return new Talk { Lines = no == Refusal.None ? taught.ready : no == Refusal.PointsLeft ? taught.unspent : taught.tooSoon, Offer = no == Refusal.None ? Promotion(taught) : null };
            }
            SkillDef lesson = hero.Skills.All.FirstOrDefault(s => s.Gift && s.favor.npc == npc.displayName);
            if (lesson != null) return hero.Skills.RankOf(lesson.id) > 0 ? new Talk { Lines = lesson.favor.thanks } : new Talk { Lines = lesson.favor.ask, Offer = Errand(lesson) };
            return new Talk { Lines = npc.lines };
        }

        private static Proposal Promotion(ClassDef to) => new Proposal
        {
            Title = "Tornar-se " + to.name, Button = "Aceitar",
            Text = new[] { to.text, "Seu nível, seus atributos, seu equipamento e o que você já sabe continuam.", "O nível de classe recomeça em 1 e as habilidades de " + to.name + " se abrem (K)." },
            Allowed = () => Progress.Hero.CanPromote(to), Accept = () => Progress.Promote(to)
        };

        private static Proposal Errand(SkillDef s) => new Proposal
        {
            Title = "Favor: " + s.favor.npc, Button = "Entregar", Skill = s.id, Needs = s.favor.needs,
            Text = new[] { "Você aprende " + s.name + ".", s.text },
            Allowed = () => Progress.Hero.CanDoFavor(s), Accept = () => { Progress.DoFavor(s); Hud.Current.Say(s.favor.npc, s.favor.thanks); }
        };
    }
}
