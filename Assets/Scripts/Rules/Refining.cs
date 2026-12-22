using System;
using System.Collections.Generic;
using System.Linq;

namespace Solverde.Rules
{
    /// <summary>O que uma peca ganha a cada grau de refino. Tudo zero = nao se refina.</summary>
    [Serializable]
    public class RefineGain { public int attack, maxHp, evasion; public bool Any => attack > 0 || maxHp > 0 || evasion > 0; }

    /// <summary>Custo e chance de chegar a um grau.</summary>
    [Serializable]
    public class RefineStep
    {
        /// <summary>Moedas. Igual para qualquer peca: como o grau passa de uma para outra, cobrar pelo preco faria valer a pena refinar a mais barata.</summary>
        public int gold;
        public float chance;
        public Stack[] needs;
    }

    /// <summary>Resultado de uma tentativa. Falhar gasta moedas e material; a peca fica como estava.</summary>
    public struct RefineResult
    {
        public Refusal refusal;
        public bool success;
        /// <summary>A peca depois da tentativa.</summary>
        public string item;
    }

    /// <summary>
    /// Refino de equipamento. Cada grau e um item proprio nas tabelas ("espada_aco+2"), criado a partir da peca comum:
    /// mochila, equipamento, comparacao e venda nao precisam saber que o refino existe.
    /// </summary>
    [Serializable]
    public class Refining
    {
        /// <summary>Quem faz o servico.</summary>
        public string npc;
        public RefineStep[] steps;
        /// <summary>Taxa para passar o grau a outra peca, como parte do preco de quem recebe.</summary>
        public float inheritRate;
        public int InheritCost(Item to) => Math.Max(1, (int)Math.Round(to.price * inheritRate));

        public static string Id(string origin, int grade) => grade > 0 ? origin + "+" + grade : origin;
        public static string Origin(string id) { int i = id.IndexOf('+'); return i < 0 ? id : id.Substring(0, i); }
        public static int Grade(string id) { int i = id.IndexOf('+'); return i >= 0 && int.TryParse(id.Substring(i + 1), out int n) ? n : 0; }

        /// <summary>Os itens mais uma versao por grau de cada peca que aceita refino.</summary>
        public IEnumerable<Item> Expand(IEnumerable<Item> items)
        {
            foreach (Item i in items)
            {
                yield return i;
                if (i.refine == null || !i.refine.Any) continue;
                for (int g = 1; g <= steps.Length; g++) yield return i.AtGrade(g);
            }
        }

        /// <summary>Passo que leva esta peca ao proximo grau; nulo se nao ha.</summary>
        public RefineStep Next(Item piece) => piece.refine != null && piece.refine.Any && piece.Grade < steps.Length ? steps[piece.Grade] : null;
    }
}
