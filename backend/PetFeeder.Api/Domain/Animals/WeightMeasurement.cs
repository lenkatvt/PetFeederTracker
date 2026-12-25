namespace PetFeeder.Api.Domain.Animals;

public class WeightMeasurement
{
    public Guid Id { get; private set; }
    public Guid AnimalId { get; private set; }
    public DateOnly MeasuredOn { get; private set; }
    public int Grams { get; private set; }

    internal WeightMeasurement(Guid animalId, DateOnly measuredOn, int grams)
    {
        Id = Guid.CreateVersion7();
        AnimalId = animalId;
        MeasuredOn = measuredOn;
        Grams = grams;
    }
}
