using System;
using System.Linq;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    [Serializable]
    public class MonsterData
    {
        public string id, name;
        /// <summary>Comportamentos combinados: aggressive, assist, looter, detector. Vazio = passivo.</summary>
        public string[] traits;
        /// <summary>Chefe: barra propria no alto da tela e ausencia lembrada ao trocar de mapa.</summary>
        public bool boss;
        /// <summary>Ate onde vai o chamado de bando, em tiles.</summary>
        public float help;
        public float sight, leash, speed, height, respawn;
        /// <summary>Velocidade da investida contra quem esta longe, para ninguem o vencer so correndo em volta. 0 = nao investe.</summary>
        public float rush;
        public const float RushFrom = 2f;
        public float Pace(float distance) => rush > 0f && distance > RushFrom ? rush : speed;
        public Stats stats;
        public int exp;
        public Loot[] loot;
        public MobSkill[] skills;

        [NonSerialized] private MonsterTraits? combined;
        public MonsterTraits Traits => combined ??= traits == null ? MonsterTraits.None : traits.Aggregate(MonsterTraits.None, (sum, t) => sum | (MonsterTraits)Enum.Parse(typeof(MonsterTraits), t, true));
        public bool Has(MonsterTraits t) => (Traits & t) == t;
    }

    /// <summary>Atributos dos monstros, editaveis em Resources/Data/combat.json.</summary>
    [Serializable]
    public class CombatData
    {
        public MonsterData[] monsters;

        public static CombatData Load() => JsonUtility.FromJson<CombatData>(Resources.Load<TextAsset>("Data/combat").text);
        public MonsterData Monster(string id) => monsters.First(m => m.id == id);
    }
}
