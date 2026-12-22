using static BackpackGame.Model.ItemCatalog;

namespace BackpackGame.Model;

public static class EnemyFactory
{
    public const int LastWave = 5;

    public static Fighter Create(int wave)
    {
        var bag = new Backpack(4, 3);
        void Put(ItemData data, int x, int y) => bag.TryPlace(new PlacedItem(data), x, y);

        switch (wave)
        {
            case 1:
                Put(Dagger, 1, 1);
                Put(Apple, 2, 0);
                return new Fighter("slime", "Пещерный слизень", 30, bag);
            case 2:
                Put(Dagger, 0, 1);
                Put(Dagger, 2, 1);
                Put(Mushroom, 1, 0);
                return new Fighter("goblin", "Гоблин-вор", 45, bag);
            case 3:
                Put(Spiked, 0, 1);
                Put(Dagger, 3, 1);
                Put(Iron, 2, 0);
                return new Fighter("skeleton", "Скелет-воин", 72, bag);
            case 4:
                Put(PoisonDagger, 0, 1);
                Put(Mushroom, 1, 2);
                Put(Potion, 2, 0);
                Put(Storm, 3, 1);
                return new Fighter("shaman", "Болотный шаман", 125, bag);
            case LastWave:
                Put(Spiked, 0, 1);
                Put(Blade, 2, 0);
                Put(Storm, 3, 1);
                Put(Dagger, 1, 0);
                return new Fighter("dark_knight", "Тёмный рыцарь", 204, bag);
            default:
                throw new ArgumentOutOfRangeException(nameof(wave));
        }
    }
}
