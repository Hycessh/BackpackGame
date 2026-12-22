namespace BackpackGame.Model;

public record Perk(string Name, string Description, string Icon)
{
    public static readonly Perk Sharp = new("Острая заточка", "Всё оружие наносит на 2 урона больше.", "iron_sword");
    public static readonly Perk Thunder = new("Сила бури", "Каждый удар мечом вызывает молнию на 3 урона.", "storm_blade");
    public static readonly Perk Quick = new("Ловкие руки", "Время перезарядки всех предметов меньше на 20 %.", "dagger");
    public static readonly Perk Heavy = new("Тяжёлая броня", "В начале боя +10 брони. Щиты дают ещё 3 брони.", "spiked_shield");
    public static readonly Perk Toxic = new("Едкий яд", "Каждую секунду яд наносит ещё 1 урон.", "poison_shroom");
    public static readonly Perk Vampire = new("Вампиризм", "Каждый удар оружием восстанавливает 1 ХП.", "poison_dagger");
    public static readonly Perk Breath = new("Второе дыхание", "Если осталось меньше 30 % ХП, верните 15 ХП один раз за бой.", "big_potion");
    public static readonly Perk Magic = new("Магия камней", "Время перезарядки камней и зелий меньше на 30 %.", "storm_stone");

    private static readonly Perk[] all = [Sharp, Thunder, Quick, Heavy, Toxic, Vampire, Breath, Magic];

    public static IReadOnlyList<Perk> Offer(IEnumerable<Perk> owned) =>
        all.Except(owned).Shuffle().Take(3).ToList().AsReadOnly();
}
