using System;
using System.Linq;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Tabelas editaveis do jogo: Resources/Data/combat.json (heroi, crescimento, monstros) e items.json (itens, lojas, inicio).</summary>
    public class GameData
    {
        [Serializable] private class ItemsFile { public int startGold; public string startWeapon; public Stack[] startItems; public Item[] items; public Shop[] shops; }

        public GameTables Tables { get; private set; }
        /// <summary>Itens na ordem do arquivo, a mesma dos icones.</summary>
        public Item[] Items { get; private set; }
        private ItemsFile file;

        public static GameData Load()
        {
            CombatData combat = CombatData.Load();
            var file = JsonUtility.FromJson<ItemsFile>(Resources.Load<TextAsset>("Data/items").text);
            return new GameData
            {
                file = file,
                Items = file.items,
                Tables = new GameTables
                {
                    Hero = combat.hero, Growth = combat.growth,
                    Items = file.items.ToDictionary(i => i.id), Shops = file.shops.ToDictionary(s => s.npc),
                    Bounties = combat.monsters.ToDictionary(m => m.id, m => new Bounty { exp = m.exp, loot = m.loot })
                }
            };
        }

        public CharacterSave NewCharacter() => new CharacterSave { gold = file.startGold, weapon = file.startWeapon, items = file.startItems.ToList() };

        /// <summary>Converte o conteudo gravado. Formatos antigos serao migrados aqui, versao por versao.</summary>
        public static CharacterSave ParseSave(int version, string json) => JsonUtility.FromJson<CharacterSave>(json);
    }
}
