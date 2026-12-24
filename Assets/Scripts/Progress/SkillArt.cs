using System;
using UnityEngine;

namespace Solverde
{
    /// <summary>Icones e efeitos das habilidades. Gerado por Solverde > Montar mapas em Resources/Data/SkillArt.asset.</summary>
    public class SkillArt : ScriptableObject
    {
        public string[] ids;
        public Sprite[] icons, slash, spin, ward, shout;
        /// <summary>Efeitos curtos de 4 quadros, tingidos na hora, e marcas em ciclo sobre a cabeca.</summary>
        public Sprite[] arc, ring, rise, stars, mark;
        /// <summary>Flecha em 16 direcoes, a partir da direita e no sentido anti-horario; area de 3 x 3 quadros no chao.</summary>
        public Sprite[] arrow, aim;
        /// <summary>Habilidades dos monstros, na ordem de Resources/Data/combat.json.</summary>
        public MobSkillArt[] mobs;
        public Material material;
        /// <summary>Pinta o recorte de um sprite com uma cor so.</summary>
        public Material silhouette;

        private static SkillArt current;
        public static SkillArt Current => current != null ? current : current = Resources.Load<SkillArt>("Data/SkillArt");
        public Sprite Icon(string id) { int i = Array.IndexOf(ids, id); return i >= 0 ? icons[i] : Mob(id).icon; }
        public MobSkillArt Mob(string id) => Array.Find(mobs, m => m.id == id);
    }

    /// <summary>Icone, aviso no chao e as duas metades do efeito: atras e na frente dos corpos.</summary>
    [Serializable]
    public class MobSkillArt
    {
        public string id;
        public Sprite icon;
        public Sprite[] warning, back, front;
    }
}
