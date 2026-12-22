using static BackpackGame.Model.ItemCatalog;

namespace BackpackGame.Model;

public enum Phase { Menu, Prep, Battle, Reward, Victory, Defeat }

public class GameModel
{
    public const int TraySize = 3;
    public const int TimeLimit = 45;
    public const float DeathDuration = 0.85f;
    private readonly List<PlacedItem> tray = [];
    private readonly Queue<CombatEvent> events = new();
    private static readonly ItemData[][] kits =
    [
        [Sword, Whetstone],
        [Dagger, Mushroom],
        [Sword, Dagger],
        [Dagger, Dagger, Potion],
        [Sword, Storm, Apple]
    ];
    private readonly Queue<ItemData[]> remainingKits = new();
    private ItemData[]? lastKit;
    private int startingCoins;
    private PlacedItem[] startingItems = [];
    private PlacedItem[] reserve = [];
    private double remaining;
    private int battleTicks;

    public Phase Phase { get; private set; } = Phase.Menu;
    public Fighter Hero { get; private set; } = NewHero();
    public Fighter Enemy { get; private set; } = EnemyFactory.Create(1);
    public IReadOnlyList<PlacedItem> Tray => tray.AsReadOnly();
    public IReadOnlyList<Perk> Choices { get; private set; } = [];
    public IReadOnlyList<Offer> Offers { get; private set; } = [];
    public int Coins { get; private set; }
    public int Prize => Wave == EnemyFactory.LastWave ? 0 : Wave <= 2 ? 4 : 5;
    public int Wave { get; private set; } = 1;
    public int Speed { get; private set; } = 1;
    public bool Paused { get; private set; }
    public float BattleTime => battleTicks / 100f;
    public float DeathTime { get; private set; }
    public bool TimedOut => BattleTime >= TimeLimit && !Enemy.Dead && !Hero.Dead;
    public string Hint { get; private set; } = "";
    private bool Preparing => Phase == Phase.Prep && !Paused;

    private static Fighter NewHero() => new("hero", "Хранитель", 32, new Backpack(4, 3));

    public void Start()
    {
        Hero = NewHero();
        Hero.Happens += events.Enqueue;
        if (remainingKits.Count == 0)
        {
            foreach (var kit in kits.Shuffle()) remainingKits.Enqueue(kit);
            if (remainingKits.Peek() == lastKit) remainingKits.Enqueue(remainingKits.Dequeue());
        }
        lastKit = remainingKits.Dequeue();
        for (int i = 0; i < lastKit.Length; i++)
            Hero.Bag.TryPlace(new PlacedItem(lastKit[i]), i + 1, 1);
        tray.Clear();
        Coins = 3;
        Speed = 1;
        Wave = 1;
        EnterRoom();
    }

    private void EnterRoom()
    {
        startingCoins = Coins;
        startingItems = Hero.Bag.Items.Select(Copy).ToArray();
        reserve = tray.Select(Copy).ToArray();
        Offers = Shop.Open();
        Prepare();
    }

    private static PlacedItem Copy(PlacedItem item)
    {
        var copy = new PlacedItem(item.Data);
        copy.Place(null, item.X, item.Y, item.Rotated);
        return copy;
    }

    public void UndoPurchases()
    {
        if (Phase != Phase.Prep || !Paused) return;
        foreach (var item in Hero.Bag.Items.ToArray()) Hero.Bag.Remove(item);
        tray.Clear();
        foreach (var item in startingItems)
            Hero.Bag.TryPlace(Copy(item), item.X, item.Y, item.Rotated);
        tray.AddRange(reserve.Select(Copy));
        Coins = startingCoins;
        Offers = Shop.Open();
        Prepare();
    }

    private void Prepare()
    {
        Enemy = EnemyFactory.Create(Wave);
        Enemy.Happens += events.Enqueue;
        Hero.Reset();
        Paused = false;
        battleTicks = 0;
        DeathTime = 0;
        remaining = 0;
        events.Clear();
        Choices = [];
        Hint = "";
        Phase = Phase.Prep;
    }

    public void TogglePause()
    {
        if (Phase is Phase.Prep or Phase.Battle or Phase.Reward) Paused = !Paused;
    }

    public void ToggleSpeed()
    {
        if (Phase == Phase.Battle && !Paused) Speed = Speed == 1 ? 2 : 1;
    }

    public void Menu()
    {
        Paused = false;
        Phase = Phase.Menu;
        events.Clear();
    }

    public IEnumerable<CombatEvent> ReadEvents()
    {
        while (events.TryDequeue(out var e)) yield return e;
    }

    public Offer? FindOffer(PlacedItem item) =>
        Offers.FirstOrDefault(o => !o.Sold && o.Item == item);

    public bool CanDrop(PlacedItem item, int x, int y, bool rotated)
    {
        if (!Preparing || !Hero.Bag.CanPlace(item, x, y, rotated)) return false;
        if (item.Owner == Hero.Bag || tray.Contains(item)) return true;
        return FindOffer(item) is { } offer && Coins >= offer.Price;
    }

    public bool Drop(PlacedItem item, int x, int y, bool rotated)
    {
        if (!Preparing) return false;
        var offer = FindOffer(item);
        if (!CanDrop(item, x, y, rotated))
        {
            Hint = offer != null && Coins < offer.Price ? "Не хватает монет." : "Здесь предмет не помещается.";
            return false;
        }
        Hero.Bag.TryPlace(item, x, y, rotated);
        tray.Remove(item);
        if (offer != null)
        {
            Coins -= offer.Price;
            offer.Sold = true;
            events.Enqueue(new(Hero, Effect.Buy, offer.Price, item.Data.Name));
        }
        Hint = "";
        return true;
    }

    public bool Buy(Offer offer)
    {
        if (!Preparing || offer.Sold || !Offers.Contains(offer)) return false;
        var item = offer.Item;
        foreach (bool rotated in new[] { item.Rotated, !item.Rotated })
        for (int y = 0; y < Hero.Bag.Height; y++)
        for (int x = 0; x < Hero.Bag.Width; x++)
            if (Hero.Bag.CanPlace(item, x, y, rotated))
                return Drop(item, x, y, rotated);

        Hint = "Освободите место в рюкзаке.";
        return false;
    }

    public void Rotate(PlacedItem item)
    {
        if (!Preparing) return;
        Hint = "";
        if (tray.Contains(item) || FindOffer(item) != null) item.Place(null, 0, 0, !item.Rotated);
        else if (!Hero.Bag.Rotate(item)) Hint = "Для поворота нужно больше места.";
    }

    public void ReturnToTray(PlacedItem item)
    {
        if (!Preparing || item.Owner != Hero.Bag) return;
        if (tray.Count == TraySize)
        {
            Hint = "Сначала освободите место в запасе.";
            return;
        }
        Hero.Bag.Remove(item);
        tray.Add(item);
        Hint = "";
    }

    public void Craft()
    {
        if (!Preparing) return;
        Hint = "";
        while (true)
        {
            var pairs = CraftSystem.FindPairs(Hero.Bag).ToList();
            if (pairs.Count == 0) return;
            bool crafted = false;
            foreach (var pair in pairs)
            {
                if (!CraftSystem.TryCraft(Hero.Bag, pair.First, pair.Second)) continue;
                events.Enqueue(new(Hero, Effect.Craft, Message: pair.Result.Name));
                crafted = true;
                break;
            }
            if (!crafted)
            {
                Hint = "Нет места для результата. Раздвиньте предметы.";
                return;
            }
        }
    }

    public void Fight()
    {
        if (!Preparing) return;
        Craft();
        if (!Hero.Bag.Items.Any(i => i.Data.Damage + i.Data.Lightning + i.Data.Poison > 0))
        {
            Hint = "Положите в рюкзак предмет, наносящий урон.";
            return;
        }
        Hero.Reset();
        Phase = Phase.Battle;
    }

    public void Update(float dt)
    {
        if (Paused || dt <= 0 || !float.IsFinite(dt)) return;
        if (Phase != Phase.Battle) return;
        if (Hero.Dead || Enemy.Dead)
        {
            DeathTime += dt;
            if (DeathTime >= DeathDuration) Finish();
            return;
        }

        // Одинаковый шаг боя при любой частоте кадров и на обеих скоростях.
        const double step = 0.01;
        remaining += dt * Speed;
        while (remaining + 1e-7 >= step && !Hero.Dead && !Enemy.Dead)
        {
            remaining -= step;
            battleTicks++;
            Hero.Update((float)step, Enemy);
            Enemy.Update((float)step, Hero);
            if (TimedOut)
            {
                Phase = Phase.Defeat;
                break;
            }
        }
    }

    private void Finish()
    {
        if (Hero.Dead)
        {
            Phase = Phase.Defeat;
            return;
        }
        if (Wave == EnemyFactory.LastWave) Phase = Phase.Victory;
        else
        {
            Coins += Prize;
            Choices = Perk.Offer(Hero.Perks);
            Phase = Phase.Reward;
        }
    }

    public void Choose(Perk perk)
    {
        if (Paused || Phase != Phase.Reward || !Choices.Contains(perk)) return;
        Hero.AddPerk(perk);
        Hero.Grow();
        Wave++;
        EnterRoom();
    }
}
