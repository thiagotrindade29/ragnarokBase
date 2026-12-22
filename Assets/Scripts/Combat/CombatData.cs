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
        public bool aggressive;
        public float sight, leash, speed, height, respawn;
        public Stats stats;
        public int exp;
        public Loot[] loot;
    }

    /// <summary>Atributos do heroi e dos monstros, editaveis em Resources/Data/combat.json.</summary>
    [Serializable]
    public class CombatData
    {
        public Stats hero;
        public Growth growth;
        public MonsterData[] monsters;

        public static CombatData Load() => JsonUtility.FromJson<CombatData>(Resources.Load<TextAsset>("Data/combat").text);
        public MonsterData Monster(string id) => monsters.First(m => m.id == id);
    }
}
