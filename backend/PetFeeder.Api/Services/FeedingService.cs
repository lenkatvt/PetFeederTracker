using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Api.Services;

/// <param name="Id">Chosen by the app, so sending it twice stores it once.</param>
/// <param name="Planned">The moment a meal counts for, or null when it is outside the schedule.</param>
/// <param name="FedByUserId">Who gave the food, or null when that was the caller.</param>
/// <param name="Confirmed">True after the user saw the warning about double feeding.</param>
public record RegisterFeedingCommand(
    Guid Id, FeedingKind Kind, PlannedFeeding? Planned, Portion Portion, DateTime FedAt, string? Notes, bool Confirmed,
    Guid? FedByUserId = null);

/// <summary>A feeding as one user sees it.</summary>
/// <param name="ByName">Null after that person deleted their account.</param>
/// <param name="RegisteredByName">Only when someone else registered it.</param>
public record SeenFeeding(
    FeedingRecord Feeding, string? ByName, bool ByMe, bool CanUndo, string? RegisteredByName);

/// <param name="People">Who looks after the animal now. Someone else no longer counts as assigned.</param>
public record SeenDay(Guid AnimalId, FeedingDay Day, IReadOnlyDictionary<Guid, string> People);

/// <summary>The API answers with 409, and the user decides.</summary>
public class DoubleFeedingException(SeenFeeding previous, bool momentCompleted)
    : Exception("The animal probably got this meal already.")
{
    public SeenFeeding Previous { get; } = previous;
    public bool MomentCompleted { get; } = momentCompleted;
}

public class FeedingService(
    AnimalService animals, IAnimalRepository animalRepository, IScheduleRepository schedules,
    IFeedingRepository feedings, IUserProfileRepository profiles, FeedingRules rules, TimeProvider time)
{
    public const int PageSize = 20;
    public const int RecentCount = 5;

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    /// <summary>The day of every animal the caller can see.</summary>
    /// <param name="date">Today when it is null, which can differ between time zones.</param>
    public async Task<IReadOnlyList<SeenDay>> ListDaysAsync(
        CallerIdentity caller, DateOnly? date, CancellationToken cancellationToken)
    {
        if (date is { Year: < 2000 or > 2100 }) throw new DomainRuleException("The date is out of range.");

        var visible = await animals.ListAsync(caller, cancellationToken);
        var ids = visible.Select(v => v.Animal.Id).ToList();
        var people = await animalRepository.ListPeopleAsync(ids, cancellationToken);
        return (await CreateDaysAsync(ids, date, cancellationToken))
            .Select(d => new SeenDay(d.Key, d.Value, people[d.Key]))
            .ToList();
    }

    public async Task<(IReadOnlyList<SeenFeeding> Feedings, bool HasMore)> ListAsync(
        CallerIdentity caller, Guid animalId, int page, CancellationToken cancellationToken)
    {
        var visible = await animals.GetAsync(caller, animalId, cancellationToken);
        // One more than shown, to know whether there is a next page.
        var found = await feedings.ListAsync(animalId, page * PageSize, PageSize + 1, cancellationToken);
        return (await SeeAsync(visible, found.Take(PageSize).ToList(), cancellationToken), found.Count > PageSize);
    }

    /// <summary>What happened last, with all animals the caller can see.</summary>
    public async Task<IReadOnlyList<SeenFeeding>> ListRecentAsync(
        CallerIdentity caller, CancellationToken cancellationToken)
    {
        var visible = (await animals.ListAsync(caller, cancellationToken)).ToDictionary(v => v.Animal.Id);
        var found = await feedings.ListNewestAsync(visible.Keys, RecentCount, cancellationToken);
        return await SeeAsync(f => visible[f.AnimalId], found, cancellationToken);
    }

    public async Task<SeenFeeding> RegisterAsync(
        CallerIdentity caller, Guid animalId, RegisterFeedingCommand command, CancellationToken cancellationToken)
    {
        var visible = await animals.GetAsync(caller, animalId, cancellationToken);
        var feeding = await feedings.ExclusivelyAsync(
            () => AddOnceAsync(visible, command, cancellationToken), cancellationToken);
        return (await SeeAsync(visible, [feeding], cancellationToken)).Single();
    }

    public async Task UndoAsync(CallerIdentity caller, Guid id, CancellationToken cancellationToken)
    {
        var feeding = await feedings.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("This feeding does not exist.");
        var visible = await animals.GetAsync(caller, feeding.AnimalId, cancellationToken);
        if (!CanUndo(visible, feeding)) throw new NotAllowedException("You may only undo your own feedings.");

        feeding.Undo(Now);
        await feedings.SaveChangesAsync(cancellationToken);
    }

    private async Task<FeedingRecord> AddOnceAsync(
        VisibleAnimal visible, RegisterFeedingCommand command, CancellationToken cancellationToken)
    {
        var animalId = visible.Animal.Id;
        if (await feedings.FindAsync(command.Id, cancellationToken) is { } existing)
        {
            return existing.AnimalId == animalId && existing.RegisteredByUserId == visible.UserId
                ? existing
                : throw new DomainRuleException("This id is already used.");
        }

        var fedBy = command.FedByUserId ?? visible.UserId;
        if (fedBy != visible.UserId)
        {
            var people = await animalRepository.ListPeopleAsync([animalId], cancellationToken);
            if (!people[animalId].ContainsKey(fedBy))
                throw new DomainRuleException("This person does not look after the animal.");
        }

        if (command.Kind == FeedingKind.Snack)
        {
            if (command.Planned is not null) throw new DomainRuleException("A snack does not count for the schedule.");
            return await AddAsync(FeedingRecord.Snack(
                command.Id, animalId, fedBy, command.Portion, command.FedAt, Now, command.Notes, visible.UserId));
        }

        var meal = FeedingRecord.Meal(
            command.Id, animalId, fedBy, command.Portion, command.FedAt, Now, command.Planned, command.Notes,
            visible.UserId);
        var schedule = command.Planned is { } planned
            ? await FindScheduleAsync(animalId, planned, command, cancellationToken)
            : null;
        if (!command.Confirmed) await RequireNotFedYetAsync(visible, meal, schedule, cancellationToken);
        return await AddAsync(meal);

        async Task<FeedingRecord> AddAsync(FeedingRecord feeding)
        {
            feedings.Add(feeding);
            await feedings.SaveChangesAsync(cancellationToken);
            return feeding;
        }
    }

    private async Task<FeedingSchedule> FindScheduleAsync(
        Guid animalId, PlannedFeeding planned, RegisterFeedingCommand command, CancellationToken cancellationToken)
    {
        var schedule = await schedules.FindByMomentAsync(animalId, planned.MomentId, cancellationToken)
            ?? throw new DomainRuleException("This feeding moment does not exist.");
        schedule.Moments.Single(m => m.Id == planned.MomentId).RequireFits(
            planned.Date, command.Portion, command.FedAt, await TimeZoneOfAsync(animalId, cancellationToken));
        return schedule;
    }

    private async Task RequireNotFedYetAsync(
        VisibleAnimal visible, FeedingRecord meal, FeedingSchedule? schedule, CancellationToken cancellationToken)
    {
        DayMoment? planned = null;
        if (schedule is not null)
        {
            var days = await CreateDaysAsync([meal.AnimalId], meal.PlannedDate, cancellationToken);
            planned = days[meal.AnimalId].For(schedule.Moments.Single(m => m.Id == meal.FeedingMomentId));
        }

        var recent = await feedings.ListBetweenAsync(
            meal.AnimalId, meal.FedAt - rules.Repeat, meal.FedAt + rules.Repeat, cancellationToken);
        if (DoubleFeeding.Find(meal, recent, schedule, planned, rules) is not { } found) return;

        var previous = (await SeeAsync(visible, [found.Previous], cancellationToken)).Single();
        throw new DoubleFeedingException(previous, found.MomentCompleted);
    }

    private async Task<IReadOnlyDictionary<Guid, FeedingDay>> CreateDaysAsync(
        IReadOnlyCollection<Guid> animalIds, DateOnly? date, CancellationToken cancellationToken)
    {
        var now = Now;
        var timeZones = await animalRepository.ListTimeZonesAsync(animalIds, cancellationToken);
        var days = new Dictionary<Guid, FeedingDay>();

        foreach (var group in timeZones.GroupBy(z => z.Value, z => z.Key))
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(group.Key);
            var day = date ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, timeZone));
            var ids = group.ToList();

            // A day is at most two days wide around its date, whatever the time zone. The day itself picks what applies.
            var start = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var versions = (await schedules.ListBetweenAsync(
                ids, start.AddDays(-1), start.AddDays(2), cancellationToken)).ToLookup(s => s.AnimalId);
            var meals = (await feedings.ListPlannedForAsync(ids, day, cancellationToken)).ToLookup(m => m.AnimalId);

            foreach (var id in ids)
            {
                days[id] = FeedingDay.Create(day, versions[id].ToList(), meals[id].ToList(), timeZone, rules, now);
            }
        }

        return days;
    }

    private async Task<TimeZoneInfo> TimeZoneOfAsync(Guid animalId, CancellationToken cancellationToken) =>
        TimeZoneInfo.FindSystemTimeZoneById(
            (await animalRepository.ListTimeZonesAsync([animalId], cancellationToken))[animalId]);

    private Task<IReadOnlyList<SeenFeeding>> SeeAsync(
        VisibleAnimal visible, IReadOnlyCollection<FeedingRecord> found, CancellationToken cancellationToken) =>
        SeeAsync(_ => visible, found, cancellationToken);

    private async Task<IReadOnlyList<SeenFeeding>> SeeAsync(
        Func<FeedingRecord, VisibleAnimal> animalOf, IReadOnlyCollection<FeedingRecord> found,
        CancellationToken cancellationToken)
    {
        var people = found.SelectMany(f => new[] { f.FedByUserId, f.RegisteredByUserId }).OfType<Guid>().Distinct().ToList();
        var names = await profiles.ListNamesAsync(people, cancellationToken);
        return found
            .Select(f => new SeenFeeding(
                f, NameOf(f.FedByUserId), f.FedByUserId == animalOf(f).UserId, CanUndo(animalOf(f), f),
                f.RegisteredByUserId == f.FedByUserId ? null : NameOf(f.RegisteredByUserId)))
            .ToList();

        string? NameOf(Guid? userId) => userId is { } id ? names[id] : null;
    }

    private static bool CanUndo(VisibleAnimal visible, FeedingRecord feeding) =>
        visible.CanEdit || feeding.FedByUserId == visible.UserId || feeding.RegisteredByUserId == visible.UserId;
}
