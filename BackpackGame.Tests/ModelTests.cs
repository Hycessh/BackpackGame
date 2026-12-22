using BackpackGame.Model;
using static BackpackGame.Model.ItemCatalog;

namespace BackpackGame.Tests;

public class ModelTests
{
    private GameModel game = null!;
    private Fighter hero = null!;
    private Fighter enemy = null!;
    private Backpack bag = null!;

    [SetUp]
    public void Start()
    {
        game = new GameModel();
        // Для проверок конкретных рецептов нужен старт с мечом и камнем.
        for (int i = 0; i < 5; i++)
        {
            game.Start();
            if (game.Hero.Bag.At(2, 1)?.Data == Whetstone) break;
        }
        hero = new Fighter("hero", "Герой", 40, new Backpack());
        enemy = EnemyFactory.Create(1);
        bag = hero.Bag;
    }

    [Test]
    public void EveryKitCanWinFirstRoomAndDoesNotRepeat()
    {
        var run = new GameModel();
        string previous = "";
        for (int cycle = 0; cycle < 4; cycle++)
        {
            var kits = new HashSet<string>();
            for (int i = 0; i < 5; i++)
            {
                run.Start();
                string kit = string.Join(",", run.Hero.Bag.Items.Select(item => item.Data.Id));
                Assert.That(kit, Is.Not.EqualTo(previous));
                Assert.That(kits.Add(kit), Is.True);
                previous = kit;
                run.Fight();
                run.Update(46);
                run.Update(1);
                Assert.That(run.Phase, Is.EqualTo(Phase.Reward), kit);
            }
        }
    }

    private PlacedItem Put(ItemData data, int x, int y)
    {
        var item = new PlacedItem(data);
        Assert.That(bag.TryPlace(item, x, y), Is.True);
        return item;
    }

    [TestCase(-1, 0)]
    [TestCase(0, -1)]
    [TestCase(5, 0)]
    [TestCase(2, 3)]
    public void ShieldMustFit(int x, int y)
    {
        Assert.That(bag.TryPlace(new(Shield), x, y), Is.False);
        Assert.That(bag.Items, Is.Empty);
    }

    [Test]
    public void CollisionKeepsOriginalPosition()
    {
        var sword = Put(Sword, 1, 2);
        Put(Shield, 2, 1);
        Assert.That(bag.TryPlace(sword, 3, 2), Is.False);
        Assert.That(bag.At(1, 3), Is.SameAs(sword));
    }

    [Test]
    public void RotationReleasesOldCells()
    {
        var sword = Put(Sword, 0, 0);
        Assert.That(bag.Rotate(sword), Is.True);
        Assert.That(bag.At(1, 0), Is.SameAs(sword));
        Assert.That(bag.At(0, 1), Is.Null);
        Assert.That(bag.Items, Has.Count.EqualTo(1));
    }

    [Test]
    public void FailedRotationCannotCrossWall()
    {
        var sword = Put(Sword, 5, 2);
        Assert.That(bag.Rotate(sword), Is.False);
        Assert.That(sword.Rotated, Is.False);
    }

    [Test]
    public void SameItemCannotEnterTwoBags()
    {
        var item = Put(Dagger, 2, 2);
        Assert.That(enemy.Bag.TryPlace(item, 0, 0), Is.False);
        Assert.That(bag.Remove(item), Is.True);
        Assert.That(bag.At(2, 2), Is.Null);
    }

    [Test]
    public void EveryRecipeWorksAlongSharedEdge()
    {
        foreach (var recipe in CraftSystem.Recipes)
        {
            bag = new Backpack();
            var a = Put(recipe.First, 0, 0);
            var b = Put(recipe.Second, a.Width, a.Height - 1);
            Assert.That(CraftSystem.TryCraft(bag, b, a), Is.True);
            Assert.That(bag.Items.Single().Data, Is.EqualTo(recipe.Result));
        }
    }

    [TestCase(1, 2)]
    [TestCase(2, 0)]
    public void DiagonalOrDistantItemsStaySeparate(int x, int y)
    {
        var sword = Put(Sword, 0, 0);
        var stone = Put(Whetstone, x, y);
        Assert.That(CraftSystem.TryCraft(bag, sword, stone), Is.False);
        Assert.That(bag.Items, Has.Count.EqualTo(2));
    }

    [Test]
    public void NoRoomForBladePreservesBothIngredients()
    {
        bag = new Backpack(2, 2);
        var sword = Put(Iron, 0, 0);
        var stone = Put(Storm, 1, 1);
        Assert.That(CraftSystem.TryCraft(bag, sword, stone), Is.False);
        Assert.That(bag.At(0, 1), Is.SameAs(sword));
        Assert.That(bag.At(1, 1), Is.SameAs(stone));
    }

    [Test]
    public void StoneAffectsOnlyAdjacentWeapons()
    {
        var dagger = Put(Dagger, 1, 1);
        var sword = Put(Sword, 3, 0);
        Put(Whetstone, 1, 2);
        Assert.That(hero.Damage(dagger), Is.EqualTo(3));
        Assert.That(hero.Damage(sword), Is.EqualTo(4));
    }

    [Test]
    public void HeavyArmorAndShieldAbsorbDamageFirst()
    {
        hero.AddPerk(Perk.Heavy);
        Put(Shield, 0, 0);
        hero.Reset();
        hero.Update(2.4f, enemy);
        Assert.That(hero.Armor, Is.EqualTo(19));
        hero.TakeDamage(23);
        Assert.That(hero.Hp, Is.EqualTo(36));
        Assert.That(hero.Armor, Is.Zero);
    }

    [Test]
    public void ThunderAddsSeparateLightningHit()
    {
        var effects = new List<CombatEvent>();
        enemy.Happens += effects.Add;
        hero.AddPerk(Perk.Thunder);
        Put(Sword, 0, 0);
        hero.Update(1.8f, enemy);
        Assert.That(enemy.Hp, Is.EqualTo(enemy.MaxHp - 7));
        Assert.That(effects.Last(), Is.EqualTo(new CombatEvent(enemy, Effect.Lightning, 3)));
    }

    [Test]
    public void PoisonTicksOncePerSecondAndDecays()
    {
        hero.AddPerk(Perk.Toxic);
        Put(Mushroom, 0, 0);
        hero.Update(2.2f, enemy);
        enemy.Update(0.9f, hero);
        Assert.That(enemy.Hp, Is.EqualTo(enemy.MaxHp - 0));
        enemy.Update(0.1f, hero);
        Assert.That(enemy.Hp, Is.EqualTo(enemy.MaxHp - 3));
        Assert.That(enemy.Poison, Is.EqualTo(1));
        enemy.Update(1, hero);
        Assert.That(enemy.Hp, Is.EqualTo(enemy.MaxHp - 5));
        Assert.That(enemy.Poison, Is.Zero);
    }

    [Test]
    public void BreathWorksOnceAndResetsBetweenBattles()
    {
        hero.AddPerk(Perk.Breath);
        hero.TakeDamage(29);
        Assert.That(hero.Hp, Is.EqualTo(26));
        hero.TakeDamage(16);
        Assert.That(hero.Hp, Is.EqualTo(10));
        hero.Reset();
        hero.TakeDamage(30);
        Assert.That(hero.Hp, Is.EqualTo(25));
    }

    [Test]
    public void WeaponPerksStack()
    {
        hero.AddPerk(Perk.Sharp);
        hero.AddPerk(Perk.Vampire);
        hero.TakeDamage(5);
        Put(Dagger, 0, 0);
        hero.Update(1.1f, enemy);
        Assert.That(hero.Hp, Is.EqualTo(36));
        Assert.That(enemy.Hp, Is.EqualTo(enemy.MaxHp - 4));
    }

    [Test]
    public void MagicOnlySpeedsUpPotionsAndStones()
    {
        hero.AddPerk(Perk.Quick);
        hero.AddPerk(Perk.Magic);
        Assert.That(hero.Cooldown(Potion), Is.EqualTo(1.68).Within(0.001));
        Assert.That(hero.Cooldown(Storm), Is.EqualTo(1.4).Within(0.001));
        Assert.That(hero.Cooldown(Dagger), Is.EqualTo(0.88).Within(0.001));
    }

    private Offer Find(ItemData data) => game.Offers.Single(o => o.Item.Data == data);

    private void FinishBattle()
    {
        game.Fight();
        game.Update(46);
        game.Update(1);
    }

    [Test]
    public void ReducedBagAndThreeReserves()
    {
        Assert.That(game.Hero.Bag.Width, Is.EqualTo(4));
        Assert.That(game.Hero.Bag.Height, Is.EqualTo(3));
        Assert.That(GameModel.TraySize, Is.EqualTo(3));
        Assert.That(game.Tray, Is.Empty);
    }

    [Test]
    public void PurchaseChargesOnceAndStaysBoughtAfterMoving()
    {
        var offer = Find(Dagger);
        int start = game.Coins;
        Assert.That(game.Drop(offer.Item, 1, 1, false), Is.False);
        Assert.That(game.Coins, Is.EqualTo(start));
        Assert.That(game.Drop(offer.Item, 0, 0, false), Is.True);
        Assert.That(game.Coins, Is.EqualTo(start - offer.Price));
        Assert.That(game.Buy(offer), Is.False);
        game.ReturnToTray(offer.Item);
        Assert.That(game.Tray, Does.Contain(offer.Item));
        Assert.That(game.Drop(offer.Item, 0, 1, false), Is.True);
        Assert.That(game.Coins, Is.EqualTo(start - offer.Price));
    }

    [Test]
    public void CannotBuyWithoutMoneyOrForgePrice()
    {
        int start = game.Coins;
        var storm = Find(Storm);
        Assert.That(game.Buy(storm), Is.False);
        Assert.That(game.Buy(new Offer(storm.Item, 0)), Is.False);
        Assert.That(game.Drop(new PlacedItem(Blade), 0, 0, false), Is.False);
        Assert.That(game.Coins, Is.EqualTo(start));
        Assert.That(storm.Sold, Is.False);
    }

    [Test]
    public void FullBagDoesNotConsumeCoins()
    {
        for (int x = 0; x < 4; x++)
        for (int y = 0; y < 3; y++)
            if (game.Hero.Bag.At(x, y) == null)
                game.Hero.Bag.TryPlace(new PlacedItem(Dagger), x, y);
        int before = game.Coins;
        Assert.That(game.Buy(Find(Potion)), Is.False);
        Assert.That(game.Coins, Is.EqualTo(before));
        Assert.That(Find(Potion).Sold, Is.False);
    }

    [Test]
    public void PauseAndSpeedControlSimulation()
    {
        game.Fight();
        game.ToggleSpeed();
        game.TogglePause();
        game.Update(10);
        Assert.That(game.BattleTime, Is.Zero);
        game.TogglePause();
        game.Update(0.8f);
        Assert.That(game.Enemy.Hp, Is.EqualTo(game.Enemy.MaxHp - 7));
        Assert.That(game.Buy(Find(Dagger)), Is.False);
    }

    [Test]
    public void VictoryPaysOnceWithoutAddingItems()
    {
        int before = game.Coins;
        game.Fight();
        var equipment = game.Hero.Bag.Items.ToArray();
        game.Update(30);
        Assert.That(game.Enemy.Dead, Is.True);
        Assert.That(game.Phase, Is.EqualTo(Phase.Battle));
        game.Update(1);
        game.Update(10);
        Assert.That(game.Phase, Is.EqualTo(Phase.Reward));
        Assert.That(game.Coins, Is.EqualTo(before + game.Prize));
        Assert.That(game.Choices, Is.Unique.And.Count.EqualTo(3));
        game.Choose(game.Choices[0]);
        Assert.That(game.Hero.MaxHp, Is.EqualTo(40));
        Assert.That(game.Wave, Is.EqualTo(2));
        Assert.That(game.Tray, Is.Empty);
        Assert.That(game.Hero.Bag.Items, Is.EqualTo(equipment));
        Assert.That(game.Coins, Is.EqualTo(before + 4));
    }

    [Test]
    public void DefeatWaitsForNewRun()
    {
        FinishBattle();
        game.Choose(game.Choices[0]);
        Assert.That(game.Wave, Is.EqualTo(2));
        game.Buy(Find(Potion));
        game.Fight();
        game.ToggleSpeed();
        game.Hero.TakeDamage(99);
        game.Update(1);
        game.Update(1);
        Assert.That(game.Phase, Is.EqualTo(Phase.Defeat));
        game.Update(60);
        Assert.That(game.Phase, Is.EqualTo(Phase.Defeat));
        Assert.That(game.Wave, Is.EqualTo(2));
        game.Start();
        Assert.That(game.Wave, Is.EqualTo(1));
        Assert.That(game.Phase, Is.EqualTo(Phase.Prep));
        Assert.That(game.Hero.Bag.Items.Select(i => i.Data), Does.Not.Contain(Whetstone));
        Assert.That(game.Hero.Hp, Is.EqualTo(32));
        Assert.That(game.Hero.Perks, Is.Empty);
        Assert.That(game.Coins, Is.EqualTo(3));
        Assert.That(game.Speed, Is.EqualTo(1));
        Assert.That(Find(Potion).Sold, Is.False);
    }

    [Test]
    public void StalemateWaitsForNewRun()
    {
        game.ReturnToTray(game.Hero.Bag.At(1, 1)!);
        game.ReturnToTray(game.Hero.Bag.At(2, 1)!);
        Assert.That(game.Drop(Find(Dagger).Item, 0, 0, false), Is.True);
        Assert.That(game.Hero.Bag.TryPlace(new PlacedItem(Shield), 0, 1), Is.True);
        FinishBattle();
        Assert.That(game.Phase, Is.EqualTo(Phase.Defeat));
        Assert.That(game.TimedOut, Is.True);
        game.Update(60);
        Assert.That(game.Phase, Is.EqualTo(Phase.Defeat));
        game.Start();
        Assert.That(game.Phase, Is.EqualTo(Phase.Prep));
        Assert.That(game.Tray, Is.Empty);
        Assert.That(game.TimedOut, Is.False);
    }

    [Test]
    public void ChainCraftSpendsEachIngredientOnce()
    {
        game.Hero.Bag.TryPlace(new PlacedItem(Storm), 1, 0);
        game.Craft();
        Assert.That(game.Hero.Bag.Items.Single().Data, Is.EqualTo(Blade));
        Assert.That(game.ReadEvents().Select(e => e.Message), Is.EqualTo(new[] { Iron.Name, Blade.Name }));
        Assert.That(game.ReadEvents(), Is.Empty);
    }

    [Test]
    public void PausedPrepRejectsInventoryChanges()
    {
        game.TogglePause();
        game.Craft();
        game.Rotate(Find(Apple).Item);
        game.Fight();
        Assert.That(game.Buy(Find(Potion)), Is.False);
        Assert.That(Find(Apple).Item.Rotated, Is.False);
        Assert.That(game.Hero.Bag.At(1, 1)!.Data, Is.EqualTo(Sword));
        Assert.That(game.Phase, Is.EqualTo(Phase.Prep));
    }

    [Test]
    public void UndoRestoresItemsAfterCraft()
    {
        int initial = game.Coins;
        game.Buy(Find(Dagger));
        game.Craft();
        game.TogglePause();
        game.UndoPurchases();
        Assert.That(game.Hero.Bag.Items.Select(i => i.Data), Is.EqualTo(new[] { Sword, Whetstone }));
        Assert.That(game.Coins, Is.EqualTo(initial));
        Assert.That(game.Offers.Any(o => o.Sold), Is.False);
        Assert.That(game.Paused, Is.False);
        Assert.That(game.Buy(Find(Dagger)), Is.True);
    }

    [Test]
    public void RepeatedUndoCannotGenerateCoinsOrLoseReserve()
    {
        game.Buy(Find(Potion));
        game.ReturnToTray(game.Hero.Bag.At(0, 0)!);
        FinishBattle();
        game.Choose(game.Choices[0]);
        int before = game.Coins;
        for (int i = 0; i < 2; i++)
        {
            game.Drop(game.Tray[0], 0, 0, false);
            game.Buy(Find(Dagger));
            game.TogglePause();
            game.UndoPurchases();
            Assert.That(game.Coins, Is.EqualTo(before));
            Assert.That(game.Tray.Single().Data, Is.EqualTo(Potion));
            Assert.That(game.Hero.Bag.Items.Single().Data, Is.EqualTo(Iron));
            Assert.That(game.Wave, Is.EqualTo(2));
        }
    }

    [Test]
    public void ShopRefreshesOnlyInNextRoom()
    {
        var offer = Find(Dagger);
        game.Buy(offer);
        FinishBattle();
        game.Choose(game.Choices[0]);
        Assert.That(Find(Dagger).Sold, Is.False);
        Assert.That(game.Buy(offer), Is.False);
        Assert.That(game.Buy(Find(Dagger)), Is.True);
    }

    [Test]
    public void CanFinishFiveRoomsWithPurchasedGear()
    {
        void BuyAt(ItemData data, int x, int y) =>
            Assert.That(game.Drop(Find(data).Item, x, y, false), Is.True, data.Name);

        BuyAt(Dagger, 0, 0);
        for (int wave = 1; wave <= 5; wave++)
        {
            if (wave == 2) BuyAt(Mushroom, 0, 1);
            if (wave == 3)
            {
                BuyAt(Apple, 2, 1);
                BuyAt(Potion, 3, 1);
            }
            if (wave == 4) BuyAt(Storm, 1, 0);
            if (wave == 5)
            {
                BuyAt(Dagger, 0, 2);
                BuyAt(Potion, 3, 0);
            }
            int expected = game.Coins + (wave == 5 ? 0 : game.Prize);
            FinishBattle();
            Assert.That(game.Coins, Is.EqualTo(expected), $"Комната {wave}");
            if (wave == 5) break;
            Assert.That(game.Phase, Is.EqualTo(Phase.Reward));
            Assert.That(game.Choices.Intersect(game.Hero.Perks), Is.Empty);
            game.Choose(game.Choices.First(p => p != Perk.Heavy && p != Perk.Toxic));
        }
        Assert.That(game.Phase, Is.EqualTo(Phase.Victory));
    }
}
