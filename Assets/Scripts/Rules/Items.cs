using System;
using System.Collections.Generic;
using System.Linq;

namespace Solverde.Rules
{
    public static class ItemKind { public const string Material = "material", Potion = "potion", Weapon = "weapon", Armor = "armor", Charm = "charm", Shield = "shield", Head = "head", Boots = "boots";
        /// <summary>Flechas: ficam na mochila e uma delas e a escolhida para o arco.</summary>
        public const string Ammo = "ammo";
        /// <summary>Lugares onde se veste uma peca, na ordem da tela.</summary>
        public static readonly string[] Worn = { Weapon, Shield, Head, Armor, Boots, Charm }; }

    [Serializable]
    public class Item
    {
        public string id, name, text, kind;
        /// <summary>Tipo de equipamento (espada, escudo, leve...). A classe diz quais aceita.</summary>
        public string type;
        /// <summary>2 = ocupa tambem o lugar do escudo.</summary>
        public int hands;
        public AttributeValue[] attributes;
        /// <summary>Pocao que tira o veneno.</summary>
        public bool cure;
        /// <summary>Elemento que a arma ou a flecha da aos golpes. O da flecha vale mais.</summary>
        public string element;
        public int price, level, heal, attack, defense, maxHp, evasion;
        public float critical;
        /// <summary>Arco: ate onde atira, em tiles. 0 = arma de perto.</summary>
        public float range;
        /// <summary>Quantos cabem numa pilha da mochila; 0 = o normal.</summary>
        public int stack;
        public RefineGain refine;
        /// <summary>Id da peca comum e grau de refino desta versao.</summary>
        public string Origin => Refining.Origin(id);
        public int Grade => Refining.Grade(id);
        public int Stack => stack > 0 ? stack : Bag.MaxStack;
        public bool Bow => kind == ItemKind.Weapon && range > 0f;
        public bool Wearable => Array.IndexOf(ItemKind.Worn, kind) >= 0;
        public int Bonus(string attribute) => attributes == null ? 0 : attributes.Where(a => a.id == attribute).Sum(a => a.value);

        internal Item AtGrade(int grade)
        {
            var up = (Item)MemberwiseClone();
            up.id = Refining.Id(id, grade);
            up.name = name + " +" + grade;
            up.attack += refine.attack * grade;
            up.maxHp += refine.maxHp * grade;
            up.evasion += refine.evasion * grade;
            return up;
        }
    }

    [Serializable] public class Stack { public string item; public int count;
        /// <summary>So no arquivo: grau de refino. Uma versao do jogo sem refino ignora o campo e le a peca comum.</summary>
        public int grade; }

    [Serializable]
    public class Loot
    {
        public string item;
        public float chance;

        /// <summary>Um sorteio independente por linha da tabela.</summary>
        public static List<string> Roll(Loot[] table, IDice dice) => table.Where(l => dice.Roll() < l.chance).Select(l => l.item).ToList();
    }

    [Serializable]
    public class Shop
    {
        public string npc;
        public string[] sells;
        /// <summary>Itens que compra do jogador; vazio = qualquer um.</summary>
        public string[] buys;
        /// <summary>Parte do preco paga ao jogador. Sempre menor que 1.</summary>
        public float rate;
        /// <summary>Tambem guarda itens do jogador no bau.</summary>
        public bool storage;

        /// <summary>Ninguem compra flecha: feita ou entalhada, ela sairia mais barata do que valeria.</summary>
        public bool Wants(Item item) => item.kind != ItemKind.Ammo && (buys.Length == 0 || buys.Contains(item.Origin));
        public int Offer(Item item) => Math.Max(1, (int)(item.price * rate));

        public Refusal Buy(Character who, Item item, int count)
        {
            if (count < 1 || !sells.Contains(item.id)) return Refusal.ShopRefuses;
            long total = (long)item.price * count;
            if (who.Gold < total) return Refusal.NotEnoughGold;
            if (!who.Bag.Add(item.id, count)) return Refusal.BagFull;
            who.Pay(-total);
            return Refusal.None;
        }

        public Refusal Sell(Character who, Item item, int count)
        {
            if (count < 1 || !Wants(item)) return Refusal.ShopRefuses;
            if (!who.Bag.Remove(item.id, count)) return Refusal.NotOwned;
            who.Pay((long)Offer(item) * count);
            return Refusal.None;
        }
    }

    /// <summary>Fabricar: materiais e moedas viram um lote de um item.</summary>
    [Serializable]
    public class Recipe
    {
        public string id, item;
        public int count, gold;
        public Stack[] needs;
        public bool Any => !string.IsNullOrEmpty(item); // o leitor de JSON da Unity cria o objeto mesmo sem o campo
    }

    /// <summary>Quem fabrica e o que sabe fazer.</summary>
    [Serializable] public class Crafting { public string npc; public Recipe[] recipes; }

    /// <summary>Mochila: uma pilha por item.</summary>
    public class Bag
    {
        public const int Slots = 24, MaxStack = 99, ChestSlots = 36;
        private readonly List<Stack> stacks = new List<Stack>();
        private readonly Func<string, int> limit;
        private readonly int slots;
        public IReadOnlyList<Stack> Stacks => stacks;
        /// <summary>Entrou ou saiu alguma coisa.</summary>
        public event Action Changed;

        /// <param name="limit">Tamanho da pilha de cada item; sem ele vale MaxStack.</param>
        public Bag(Func<string, int> limit = null, int slots = Slots) { this.limit = limit ?? (_ => MaxStack); this.slots = slots; }

        public int Count(string item) => stacks.Find(s => s.item == item)?.count ?? 0;
        public bool Fits(string item, int count) { int now = Count(item); return count <= limit(item) - now && (now > 0 || stacks.Count < slots); }

        /// <summary>Tudo ou nada: se nao couber, a mochila nao muda.</summary>
        public bool Add(string item, int count)
        {
            if (count < 1 || !Fits(item, count)) return false;
            Stack s = stacks.Find(q => q.item == item);
            if (s == null) stacks.Add(new Stack { item = item, count = count }); else s.count += count;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Ordena pela posicao dada a cada item.</summary>
        public void Sort(Func<string, int> order) { var sorted = stacks.OrderBy(s => order(s.item)).ToList(); stacks.Clear(); stacks.AddRange(sorted); }

        public bool Remove(string item, int count)
        {
            Stack s = stacks.Find(q => q.item == item);
            if (count < 1 || s == null || s.count < count) return false;
            if ((s.count -= count) == 0) stacks.Remove(s);
            Changed?.Invoke();
            return true;
        }
    }
}
