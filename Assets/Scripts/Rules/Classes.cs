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
        /// <summary>Ataque por ponto com um arco na mao, no lugar de attack.</summary>
        public float shot;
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

        // ---------- nivel de classe: anda separado do nivel do personagem e recomeca em 1 a cada promocao
        public int maxClassLevel, firstClassExp;
        public float classCurve;
        /// <summary>Atributo que ganha +1 ao chegar a cada nivel de classe. Vale so enquanto se esta na classe.</summary>
        public AttributeValue[] mastery;
        /// <summary>Classe de onde se chega a esta e quem promove. Vazio = classe inicial.</summary>
        public string from, trainer;
        /// <summary>O que o instrutor diz: antes da hora, com pontos de habilidade sobrando, na hora e depois.</summary>
        public string[] tooSoon, unspent, ready, done;
        /// <summary>O que o instrutor diz a quem ja seguiu outro caminho, e onde ele fica.</summary>
        public string[] other;
        public string where;
        /// <summary>O que se recebe ao entrar na classe. A arma ja vai para a mao.</summary>
        public Stack[] gifts;
        /// <summary>A classe luta com outros atributos: os pontos ja postos voltam para distribuir de novo.</summary>
        public bool respec;

        public int PointsAt(int level) => pointsPerLevel * (level - 1);
        /// <summary>Pontos de habilidade recebidos ate um nivel de classe.</summary>
        public int SkillPointsAt(int classLevel) => skillPointsPerLevel * (classLevel - 1);
        public int ClassExpToNext(int classLevel) => (int)Math.Round(firstClassExp * Math.Pow(classLevel, classCurve));
    }

    /// <summary>Um atributo do personagem, separado pela origem.</summary>
    public class AttributeScore
    {
        public AttributeDef Def;
        public int Base, Spent, Gear, Mastery, Skill;
        public int Total => Base + Spent + Gear + Mastery + Skill;
        /// <summary>Pontos que geram bonus: o valor inicial ja esta nos numeros da classe.</summary>
        public int Extra => Spent + Gear + Mastery + Skill;
    }
}
