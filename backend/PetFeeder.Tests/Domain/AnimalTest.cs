using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Groups;

namespace PetFeeder.Tests.Domain;

public class AnimalTest
{
    private static readonly DateOnly Today = new(2026, 12, 25);
    private static readonly AnimalDetails Max = new(
        " Max ", "dog", Today, Sex.Male, "Blond", "Labrador", " ", "Sensitive stomach");

    private readonly Guid _owner = Guid.NewGuid();

    [Fact]
    public void ShouldCreateAPrivateAnimal()
    {
        var animal = Animal.Create(_owner, Max, Today);

        Assert.NotEqual(Guid.Empty, animal.Id);
        Assert.Equal(_owner, animal.OwnerId);
        Assert.Null(animal.GroupId);
        Assert.Equal(("Max", "dog", Today, Sex.Male), (animal.Name, animal.SpeciesCode, animal.BirthDate, animal.Sex));
        Assert.Equal(("Blond", "Labrador", null, "Sensitive stomach"),
            (animal.Colors, animal.Breed, animal.Notes, animal.MedicalNotes));
        Assert.Null(animal.CurrentWeight);
    }

    [Fact]
    public void ShouldNeedOnlyANameAndSpecies()
    {
        var animal = Animal.Create(_owner, new AnimalDetails("Ivy", "cat"), Today);

        Assert.Null(animal.BirthDate);
        Assert.Equal(Sex.Unknown, animal.Sex);
    }

    public static TheoryData<AnimalDetails, string> InvalidDetails => new()
    {
        { Max with { Name = "" }, "The name is required." },
        { Max with { SpeciesCode = " " }, "The species is required." },
        { Max with { BirthDate = Today.AddDays(1) }, "The birth date cannot be in the future." },
        { Max with { BirthDate = new DateOnly(1899, 12, 31) }, "The birth date is too long ago." },
        { Max with { Sex = (Sex)9 }, "The sex is unknown." },
        { Max with { Colors = new string('a', 101) }, "The colors has at most 100 characters." },
        { Max with { Breed = new string('a', 101) }, "The breed has at most 100 characters." },
        { Max with { Notes = new string('a', 1001) }, "The notes has at most 1000 characters." },
        { Max with { MedicalNotes = new string('a', 1001) }, "The medical notes has at most 1000 characters." }
    };

    [Theory]
    [MemberData(nameof(InvalidDetails))]
    public void ShouldRefuseInvalidDetailsAndChangeNothing(AnimalDetails details, string message)
    {
        var animal = Animal.Create(_owner, Max, Today);

        var error = Assert.Throws<DomainRuleException>(() => animal.ChangeDetails(details, Today));

        Assert.Equal(message, error.Message);
        Assert.Equal(("Max", "dog", Sex.Male), (animal.Name, animal.SpeciesCode, animal.Sex));
    }

    [Fact]
    public void ShouldShareAndMakePrivateAgain()
    {
        var animal = Animal.Create(_owner, Max, Today);
        var group = Guid.NewGuid();

        animal.ShareWith(group);
        Assert.Equal(group, animal.GroupId);

        animal.MakePrivate();
        Assert.Null(animal.GroupId);
    }

    [Fact]
    public void ShouldReturnThePhotoThatIsReplaced()
    {
        var animal = Animal.Create(_owner, Max, Today);
        var photo = Guid.NewGuid();

        Assert.Null(animal.ChangePhoto(photo));
        Assert.Equal(photo, animal.PhotoId);

        Assert.Equal(photo, animal.ChangePhoto(null));
        Assert.Null(animal.PhotoId);
    }

    [Fact]
    public void ShouldKeepTheWeightHistoryAndShowTheLatest()
    {
        var animal = Animal.Create(_owner, Max, Today);

        animal.RecordWeight(29_500, Today, Today);
        animal.RecordWeight(28_000, Today.AddDays(-30), Today);

        Assert.Equal(2, animal.Weights.Count);
        Assert.Equal((29_500, Today, animal.Id),
            (animal.CurrentWeight!.Grams, animal.CurrentWeight.MeasuredOn, animal.CurrentWeight.AnimalId));
        Assert.DoesNotContain(animal.Weights, w => w.Id == Guid.Empty);
    }

    [Fact]
    public void ShouldCorrectAWeightOfTheSameDay()
    {
        var animal = Animal.Create(_owner, Max, Today);

        animal.RecordWeight(2_950, Today, Today);
        animal.RecordWeight(29_500, Today, Today);

        Assert.Equal(29_500, Assert.Single(animal.Weights).Grams);
    }

    [Fact]
    public void ShouldAcceptTheEarliestBirthDate()
    {
        var animal = Animal.Create(_owner, Max with { BirthDate = Animal.EarliestBirthDate }, Today);

        Assert.Equal(new DateOnly(1900, 1, 1), animal.BirthDate);
    }

    [Theory]
    [InlineData(0, 0, "The weight must be more than 0 grams.")]
    [InlineData(100, 1, "The weighing date cannot be in the future.")]
    public void ShouldRefuseAnInvalidWeight(int grams, int daysFromToday, string message)
    {
        var animal = Animal.Create(_owner, Max, Today);

        var error = Assert.Throws<DomainRuleException>(
            () => animal.RecordWeight(grams, Today.AddDays(daysFromToday), Today));

        Assert.Equal(message, error.Message);
        Assert.Empty(animal.Weights);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(GroupRole.Member, false)]
    [InlineData(GroupRole.Manager, true)]
    [InlineData(GroupRole.Owner, true)]
    public void GroupRoleShouldDecideWhoMayEdit(GroupRole? role, bool canEdit)
    {
        var visible = new VisibleAnimal(Animal.Create(_owner, Max, Today), Guid.NewGuid(), role);

        Assert.Equal(canEdit, visible.CanEdit);
        if (canEdit) visible.RequireEdit();
        else Assert.Equal("You may not change this animal.",
            Assert.Throws<NotAllowedException>(visible.RequireEdit).Message);
        Assert.Equal("Only the owner may do this.", Assert.Throws<NotAllowedException>(visible.RequireMine).Message);
    }

    [Fact]
    public void OwnerShouldBeAllowedEverything()
    {
        var visible = new VisibleAnimal(Animal.Create(_owner, Max, Today), _owner, GroupRole.Member);

        visible.RequireEdit();
        visible.RequireMine();
    }
}
