namespace PetFeeder.Api.Domain.Feeding;

/// <summary>The limits of the status calculation. They come from the settings of the API.</summary>
public record FeedingRules
{
    /// <summary>The share of the planned amount from which a moment is completed, for example 0.9.</summary>
    public decimal CompletedShare { get; }

    /// <summary>How long before its time a moment gets the status Soon.</summary>
    public TimeSpan Soon { get; }

    /// <summary>Meals closer together than this give a warning.</summary>
    public TimeSpan Repeat { get; }

    public FeedingRules(int completedPercent, int soonMinutes, int repeatMinutes)
    {
        if (completedPercent is < 1 or > 100)
            throw new DomainRuleException("The completed percentage must be from 1 to 100.");
        if (soonMinutes < 0 || repeatMinutes < 0) throw new DomainRuleException("The minutes cannot be negative.");

        CompletedShare = completedPercent / 100m;
        Soon = TimeSpan.FromMinutes(soonMinutes);
        Repeat = TimeSpan.FromMinutes(repeatMinutes);
    }
}
