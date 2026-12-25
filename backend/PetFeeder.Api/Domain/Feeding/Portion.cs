namespace PetFeeder.Api.Domain.Feeding;

public enum FoodUnit { Gram, Milliliter, Piece }

/// <summary>An amount of one kind of food.</summary>
public record Portion
{
    public const decimal MaxAmount = 100_000;
    public const int FoodTypeMaxLength = 100;

    public string FoodType { get; private init; }
    public decimal Amount { get; private init; }
    public FoodUnit Unit { get; private init; }

    public Portion(string foodType, decimal amount, FoodUnit unit)
    {
        if (amount is <= 0 or > MaxAmount)
            throw new DomainRuleException($"The amount must be more than 0 and at most {MaxAmount}.");
        if (!Enum.IsDefined(unit)) throw new DomainRuleException("The unit is unknown.");

        FoodType = Guard.RequiredText(foodType, FoodTypeMaxLength, "The food");
        Amount = amount;
        Unit = unit;
    }
}
