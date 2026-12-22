using System;
using UnityEngine;

namespace Solverde
{
    /// <summary>Icones e efeitos das habilidades. Gerado por Solverde > Montar mapas em Resources/Data/SkillArt.asset.</summary>
    public class SkillArt : ScriptableObject
    {
        public string[] ids;
        public Sprite[] icons, slash, spin, ward, shout;
        public Material material;

        private static SkillArt current;
        public static SkillArt Current => current != null ? current : current = Resources.Load<SkillArt>("Data/SkillArt");
        public Sprite Icon(string id) => icons[Array.IndexOf(ids, id)];
    }
}
