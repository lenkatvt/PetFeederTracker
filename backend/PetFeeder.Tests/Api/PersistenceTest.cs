using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Domain.Users;
using PetFeeder.Api.Infrastructure.Persistence;

namespace PetFeeder.Tests.Api;

/// <summary>Stores the whole model in a real SQLite file and reads it back.</summary>
public class PersistenceTest(PetFeederApi api) : IClassFixture<PetFeederApi>
{
    private static readonly DateTime Now = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 25);
    private static readonly Portion Kibble = new("Kibble", 62.5m, FoodUnit.Gram);
    private static readonly FeedingMomentDetails Morning = new(Weekdays.EveryDay, new TimeOnly(7, 30), Kibble);

    [Fact]
    public async Task Model_WhenStored_ThenComesBackTheSame()
    {
        var user = UserProfile.Register(Guid.NewGuid().ToString(), "bob");
        var group = Group.Create("Family", user.Id, "Europe/Brussels");
        var animal = Animal.Create(user.Id, new AnimalDetails("Max", "dog", Today), Today);
        animal.ShareWith(group.Id);
        animal.RecordWeight(29_500, Today, Today);
        var schedule = FeedingSchedule.Start(animal.Id, [Morning with { AssignedUserId = user.Id }], Now);
        var moment = schedule.Moments.Single();
        var record = FeedingRecord.Meal(
            Guid.NewGuid(), animal.Id, user.Id, Kibble, Now, Now, new PlannedFeeding(moment.Id, Today));

        await Store(user, group, animal, schedule, record);

        await InDatabase(async db =>
        {
            Assert.Equal(GroupRole.Owner, (await db.Groups.Include(g => g.Memberships).SingleAsync(g => g.Id == group.Id)).RoleOf(user.Id));
            var storedAnimal = await db.Animals.Include(a => a.Weights).SingleAsync(a => a.Id == animal.Id);
            Assert.Equal((group.Id, 29_500), (storedAnimal.GroupId!.Value, storedAnimal.CurrentWeight!.Grams));
            var storedMoment = (await db.FeedingSchedules.Include(s => s.Moments).SingleAsync(s => s.Id == schedule.Id)).Moments.Single();
            Assert.Equal((new TimeOnly(7, 30), Kibble, user.Id), (storedMoment.Time, storedMoment.Portion, storedMoment.AssignedUserId));
            var storedRecord = await db.FeedingRecords.SingleAsync(r => r.Id == record.Id);
            Assert.Equal((Now, DateTimeKind.Utc, Kibble), (storedRecord.FedAt, storedRecord.FedAt.Kind, storedRecord.Portion));
            Assert.Equal((moment.Id, Today), (storedRecord.FeedingMomentId, storedRecord.PlannedDate));
        });
    }

    [Fact]
    public async Task LoadedAnimal_WhenWeighedAgain_ThenStoresTheNewWeight()
    {
        var user = UserProfile.Register(Guid.NewGuid().ToString(), "bob");
        var animal = Animal.Create(user.Id, new AnimalDetails("Max", "dog"), Today);
        await Store(user, animal);

        await InDatabase(async db =>
        {
            var loaded = await db.Animals.Include(a => a.Weights).SingleAsync(a => a.Id == animal.Id);
            loaded.RecordWeight(29_500, Today, Today);
            await db.SaveChangesAsync();
        });

        await InDatabase(async db => Assert.Equal(1, await db.Set<WeightMeasurement>().CountAsync(w => w.AnimalId == animal.Id)));
    }

    [Fact]
    public async Task Schedule_WhenAnotherIsCurrent_ThenIsRefused()
    {
        var user = UserProfile.Register(Guid.NewGuid().ToString(), "bob");
        var animal = Animal.Create(user.Id, new AnimalDetails("Max", "dog"), Today);
        var ended = FeedingSchedule.Start(animal.Id, [Morning], Now);
        ended.End(Now);
        await Store(user, animal, ended, FeedingSchedule.Start(animal.Id, [Morning], Now));

        await Assert.ThrowsAsync<DbUpdateException>(() => Store(FeedingSchedule.Start(animal.Id, [Morning], Now)));
    }

    private Task Store(params object[] entities) => InDatabase(async db =>
    {
        db.AddRange(entities);
        await db.SaveChangesAsync();
    });

    private async Task InDatabase(Func<PetFeederDbContext, Task> work)
    {
        using var scope = api.Services.CreateScope();
        await work(scope.ServiceProvider.GetRequiredService<PetFeederDbContext>());
    }
}
