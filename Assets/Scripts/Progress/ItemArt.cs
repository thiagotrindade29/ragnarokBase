using System;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Icones dos itens. Gerado por Solverde > Montar mapas em Resources/Data/ItemArt.asset.</summary>
    public class ItemArt : ScriptableObject
    {
        public string[] ids;
        public Sprite[] icons;
        public Sprite coin, halo;
        public Material material;

        private static ItemArt current;
        public static ItemArt Current => current != null ? current : current = Resources.Load<ItemArt>("Data/ItemArt");
        public Sprite Icon(string id) => icons[Array.IndexOf(ids, Refining.Origin(id))];
    }
}
