namespace BackpackGame.Model;

public enum ItemKind { Sword, Dagger, Shield, Potion, Stone, Food, Mushroom }

public record ItemData(string Id, string Name, ItemKind Kind, int Width, int Height,
    float Cooldown, int Damage = 0, int Armor = 0, int Heal = 0, int Lightning = 0, int Poison = 0)
{
    public bool IsWeapon => Kind is ItemKind.Sword or ItemKind.Dagger;

    public string Description
    {
        get
        {
            if (Cooldown == 0) return "Соседнее оружие наносит на 1 урон больше.";
            var effects = new List<string>();
            if (Damage > 0) effects.Add($"Урон {Damage}");
            if (Armor > 0) effects.Add($"Броня +{Armor}");
            if (Heal > 0) effects.Add($"Лечение +{Heal}");
            if (Lightning > 0) effects.Add($"Молния {Lightning}");
            if (Poison > 0) effects.Add($"Яд +{Poison}");
            return string.Join("   •   ", effects);
        }
    }
}

public static class ItemCatalog
{
    public static readonly ItemData Sword = new("wooden_sword", "Деревянный меч", ItemKind.Sword, 1, 2, 1.8f, Damage: 4);
    public static readonly ItemData Dagger = new("dagger", "Кинжал", ItemKind.Dagger, 1, 1, 1.1f, Damage: 2);
    public static readonly ItemData Shield = new("wooden_shield", "Деревянный щит", ItemKind.Shield, 2, 2, 2.4f, Armor: 6);
    public static readonly ItemData Potion = new("heal_potion", "Зелье лечения", ItemKind.Potion, 1, 1, 3f, Heal: 5);
    public static readonly ItemData Whetstone = new("whetstone", "Точильный камень", ItemKind.Stone, 1, 1, 0);
    public static readonly ItemData Storm = new("storm_stone", "Грозовой камень", ItemKind.Stone, 1, 1, 2.5f, Lightning: 2);
    public static readonly ItemData Mushroom = new("poison_shroom", "Ядовитый гриб", ItemKind.Mushroom, 1, 1, 2.2f, Poison: 2);
    public static readonly ItemData Apple = new("apple", "Яблоко", ItemKind.Food, 1, 2, 2.2f, Heal: 4);

    public static readonly ItemData Iron = new("iron_sword", "Железный меч", ItemKind.Sword, 1, 2, 1.6f, Damage: 7);
    public static readonly ItemData Blade = new("storm_blade", "Грозовой клинок", ItemKind.Sword, 1, 3, 1.7f, Damage: 9, Lightning: 4);
    public static readonly ItemData PoisonDagger = new("poison_dagger", "Отравленный кинжал", ItemKind.Dagger, 1, 1, 1.1f, Damage: 3, Poison: 2);
    public static readonly ItemData Spiked = new("spiked_shield", "Шипастый щит", ItemKind.Shield, 2, 2, 2.3f, Damage: 3, Armor: 8);
    public static readonly ItemData BigPotion = new("big_potion", "Большое зелье", ItemKind.Potion, 1, 2, 2.8f, Heal: 11);
}
