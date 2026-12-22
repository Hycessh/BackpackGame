namespace BackpackGame.Model;

public class Fighter(string id, string name, int health, Backpack bag)
{
    private readonly List<Perk> perks = [];
    private bool usedBreath;
    private float poisonTime;

    public string Id { get; } = id;
    public string Name { get; } = name;
    public int MaxHp { get; private set; } = health;
    public int Hp { get; private set; } = health;
    public int Armor { get; private set; }
    public int Poison { get; private set; }
    public bool Dead => Hp == 0;
    public Backpack Bag { get; } = bag;
    public IReadOnlyList<Perk> Perks => perks.AsReadOnly();
    public event Action<CombatEvent>? Happens;

    public void AddPerk(Perk perk)
    {
        if (!perks.Contains(perk)) perks.Add(perk);
    }

    internal void Grow() => MaxHp += 8;

    public void Reset()
    {
        Hp = MaxHp;
        Armor = perks.Contains(Perk.Heavy) ? 10 : 0;
        Poison = 0;
        poisonTime = 0;
        usedBreath = false;
        foreach (var item in Bag.Items) item.Charge = 0;
    }

    public void TakeDamage(int amount, Effect kind = Effect.Damage)
    {
        if (Dead || amount <= 0) return;
        int blocked = kind == Effect.PoisonDamage ? 0 : Math.Min(Armor, amount);
        Armor -= blocked;
        if (blocked > 0) Happens?.Invoke(new(this, Effect.Armor, -blocked));
        int loss = Math.Min(Hp, amount - blocked);
        Hp -= loss;
        if (loss > 0 || kind == Effect.Lightning) Happens?.Invoke(new(this, kind, loss));
        if (Dead) Happens?.Invoke(new(this, Effect.Death));
        else if (!usedBreath && Hp < MaxHp * 0.3f && perks.Contains(Perk.Breath))
        {
            usedBreath = true;
            Heal(15);
        }
    }

    private void Heal(int amount)
    {
        int gain = Math.Min(MaxHp - Hp, amount);
        if (gain <= 0 || Dead) return;
        Hp += gain;
        Happens?.Invoke(new(this, Effect.Heal, gain));
    }

    public float Cooldown(ItemData data)
    {
        float time = data.Cooldown;
        if (perks.Contains(Perk.Quick)) time *= 0.8f;
        if (data.Kind is ItemKind.Stone or ItemKind.Potion && perks.Contains(Perk.Magic)) time *= 0.7f;
        return time;
    }

    public int Damage(PlacedItem item)
    {
        int damage = item.Data.Damage;
        if (!item.Data.IsWeapon) return damage;
        if (perks.Contains(Perk.Sharp)) damage += 2;
        return damage + Bag.Neighbors(item).Count(i => i.Data == ItemCatalog.Whetstone);
    }

    public void Update(float dt, Fighter target)
    {
        if (Dead || target.Dead || dt <= 0) return;
        TickPoison(dt, target.perks.Contains(Perk.Toxic));
        if (Dead) return;

        foreach (var item in Bag.Items)
        {
            float time = Cooldown(item.Data);
            if (time == 0) continue;
            item.Charge += dt / time;
            while (item.Charge >= 0.99999f)
            {
                item.Charge = Math.Max(0, item.Charge - 1);
                Activate(item, target);
                if (target.Dead) return;
            }
        }
    }

    private void TickPoison(float dt, bool toxic)
    {
        if (Poison == 0) return;
        poisonTime += dt;
        while (poisonTime >= 0.99999f && Poison > 0 && !Dead)
        {
            TakeDamage(Poison + (toxic ? 1 : 0), Effect.PoisonDamage);
            Poison--;
            poisonTime = Poison == 0 ? 0 : Math.Max(0, poisonTime - 1);
        }
    }

    private void Activate(PlacedItem item, Fighter target)
    {
        var data = item.Data;
        if (data.Armor > 0)
        {
            int gain = data.Armor + (perks.Contains(Perk.Heavy) ? 3 : 0);
            Armor += gain;
            Happens?.Invoke(new(this, Effect.Armor, gain));
        }
        Heal(data.Heal);
        target.TakeDamage(Damage(item));
        if (data.IsWeapon && perks.Contains(Perk.Vampire)) Heal(1);

        int lightning = data.Lightning;
        if (data.Kind == ItemKind.Sword && perks.Contains(Perk.Thunder)) lightning += 3;
        target.TakeDamage(lightning, Effect.Lightning);
        if (data.Poison > 0 && !target.Dead)
        {
            target.Poison += data.Poison;
            target.Happens?.Invoke(new(target, Effect.Poison, data.Poison));
        }
    }
}
