using System;
using System.Collections.Generic;

namespace Solverde.Rules
{
    [Serializable] public class AttributeValue { public string id; public int value; }

    /// <summary>Um atributo e o que cada ponto acima do valor inicial da classe acrescenta ao combate.</summary>
    [Serializable]
    public class AttributeDef
    {
        public string id, name, text;
        /// <summary>Depende de um sistema que ainda nao existe: nao aparece na tela nem recebe pontos.</summary>
        public bool reserved;
        public float attack, maxHp, defense, accuracy, evasion, critical;
        /// <summary>Parte a mais de velocidade de ataque: 0.1 = 10% mais golpes.</summary>
        public float haste;
    }

    /// <summary>Custo de distribuir pontos: 1 no comeco e +1 a cada costStep pontos ja postos no mesmo atributo.</summary>
    [Serializable]
    public class PointRules
    {
        public int costStep = 1;
        public int Cost(int spent) => 1 + spent / Math.Max(1, costStep);
        public int TotalCost(int spent) { int sum = 0; for (int i = 0; i < spent; i++) sum += Cost(i); return sum; }
    }

    /// <summary>
    /// Uma classe jogavel, inteira em dados. stats ja inclui o efeito dos atributos iniciais: por isso so os pontos
    /// distribuidos e os do equipamento somam bonus, e nenhum efeito conta duas vezes.
    /// </summary>
    [Serializable]
    public class ClassDef
    {
        public string id, name, text;
        public Stats stats;
        public Growth growth;
        public int pointsPerLevel;
        public AttributeValue[] attributes;
        /// <summary>Tipos de equipamento que a classe sabe usar (Item.type).</summary>
        public string[] gear;
        /// <summary>Habilidades que a classe pode aprender, na ordem da barra.</summary>
        public string[] skills;
        public int skillPointsPerLevel;

        public int PointsAt(int level) => pointsPerLevel * (level - 1);
        public int SkillPointsAt(int level) => skillPointsPerLevel * (level - 1);
    }

    /// <summary>Um atributo do personagem, separado pela origem.</summary>
    public class AttributeScore
    {
        public AttributeDef Def;
        public int Base, Spent, Gear;
        public int Total => Base + Spent + Gear;
        /// <summary>Pontos que geram bonus: o valor inicial ja esta nos numeros da classe.</summary>
        public int Extra => Spent + Gear;
    }
}
