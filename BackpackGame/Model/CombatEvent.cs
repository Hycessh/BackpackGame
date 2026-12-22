namespace BackpackGame.Model;

public enum Effect { Damage, Lightning, Armor, Heal, Poison, PoisonDamage, Craft, Buy, Death }
public record CombatEvent(Fighter Target, Effect Kind, int Amount = 0, string? Message = null);
