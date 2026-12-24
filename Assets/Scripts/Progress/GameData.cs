using System;
using System.Collections.Generic;
using System.Linq;
using Solverde.Rules;
using UnityEngine;

namespace Solverde
{
    /// <summary>Tabelas editaveis do jogo: Resources/Data: classes.json (classes e atributos), skills.json (habilidades), combat.json (monstros) e items.json (itens, lojas, refino, inicio).</summary>
    public class GameData
    {
        [Serializable] private class ItemsFile { public int startGold; public string startWeapon; public Stack[] startItems; public Item[] items; public Shop[] shops; public Refining refining; public Crafting crafting; }

        [Serializable] private class ClassesFile { public string defaultClass; public PointRules points; public AttributeDef[] attributes; public ClassDef[] classes; }

        [Serializable] private class SkillsFile { public SkillDef[] skills; }

        public GameTables Tables { get; private set; }
        /// <summary>Habilidades na ordem do arquivo, a mesma dos icones.</summary>
        public SkillDef[] Skills { get; private set; }
        /// <summary>Itens na ordem do arquivo, a mesma dos icones.</summary>
        public Item[] Items { get; private set; }
        private ItemsFile file;

        public static GameData Load()
        {
            CombatData combat = CombatData.Load();
            var file = JsonUtility.FromJson<ItemsFile>(Resources.Load<TextAsset>("Data/items").text);
            var classes = JsonUtility.FromJson<ClassesFile>(Resources.Load<TextAsset>("Data/classes").text);
            SkillDef[] skills = JsonUtility.FromJson<SkillsFile>(Resources.Load<TextAsset>("Data/skills").text).skills;
            return new GameData
            {
                Skills = skills,
                file = file,
                Items = file.items,
                Tables = new GameTables
                {
                    Classes = classes.classes.ToDictionary(c => c.id), DefaultClass = classes.defaultClass, Attributes = classes.attributes, Points = classes.points, Skills = skills.ToDictionary(s => s.id),
                    Items = file.refining.Expand(file.items).ToDictionary(i => i.id), Refining = file.refining, Crafting = file.crafting, Shops = file.shops.ToDictionary(s => s.npc),
                    Bounties = combat.monsters.ToDictionary(m => m.id, m => new Bounty { exp = m.exp, classExp = m.classExp, boss = m.boss, loot = m.loot })
                }
            };
        }

        public CharacterSave NewCharacter() => new CharacterSave { classId = Tables.DefaultClass, gold = file.startGold, weapon = file.startWeapon, items = file.startItems.ToList() };

        /// <summary>
        /// Converte o conteudo gravado, versao por versao.
        /// 2 -> 3: nao havia Aprendiz nem nivel de classe. Quem era Guerreiro continua Guerreiro, com o nivel de classe igual ao do personagem
        /// (os mesmos pontos de habilidade de antes), e recebe pronto o que se aprende como Aprendiz.
        /// 1 -> 2: nao havia classe nem pontos. Todos eram o que hoje e o Guerreiro; os pontos do nivel atual ficam livres para distribuir.
        /// </summary>
        public CharacterSave ParseSave(int version, string json)
        {
            CharacterSave save = JsonUtility.FromJson<CharacterSave>(json);
            if (save != null && version < 2) { save.classId = "guerreiro"; save.spent.Clear(); }
            if (save != null && version < 3)
            {
                save.classId = "guerreiro";
                save.classLevel = Math.Max(1, save.level);
                save.classExp = 0;
                save.skills ??= new List<AttributeValue>();
                foreach (string id in Tables.Classes["aprendiz"].skills) { save.skills.RemoveAll(s => s?.id == id); save.skills.Add(new AttributeValue { id = id, value = Tables.Skills[id].ranks.Length }); }
            }
            return save;
        }
    }
}
