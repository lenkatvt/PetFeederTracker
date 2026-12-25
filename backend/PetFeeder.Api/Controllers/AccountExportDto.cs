using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Domain.Users;
using PetFeeder.Api.Services;

namespace PetFeeder.Api.Controllers;

public record ExportedGroupDto(string Name, GroupRole MyRole);

public record ExportedWeightDto(DateOnly MeasuredOn, int Grams);

public record ExportedMomentDto(
    IReadOnlyList<DayOfWeek> Days, TimeOnly Time, string FoodType, decimal Amount, FoodUnit Unit, string? Notes,
    bool AssignedToMe);

public record ExportedScheduleDto(DateTime ValidFrom, DateTime? ValidUntil, IReadOnlyList<ExportedMomentDto> Moments);

public record ExportedReminderDto(Guid AnimalId, int? MinutesBefore, int? OverdueAfterMinutes);

/// <param name="Photo">The JPEG as a data address, which a browser can open.</param>
public record ExportedAnimalDto(
    Guid Id, string Name, string SpeciesCode, DateOnly? BirthDate, Sex Sex, string? Colors, string? Breed,
    string? Notes, string? MedicalNotes, bool IsShared, string? Photo, IReadOnlyList<ExportedWeightDto> Weights,
    IReadOnlyList<ExportedScheduleDto> Schedules);

/// <summary>Other people are not named, because that is their data.</summary>
public record ExportedFeedingDto(
    Guid AnimalId, FeedingKind Kind, string FoodType, decimal Amount, FoodUnit Unit, string? Notes, DateTime FedAt,
    DateTime RegisteredAt, DateTime? UndoneAt, bool GivenByMe, bool RegisteredByMe);

/// <param name="PushService">Only the service. The full address is a secret of the device.</param>
public record ExportedDeviceDto(string PushService, DateTime SavedAt);

/// <param name="LoginId">How the login server knows this user. It keeps the user name, e-mail address and password.</param>
public record AccountExportDto(
    DateTime ExportedAt, string LoginId, string DisplayName, Language Language, Theme Theme, string TimeZone,
    string? Photo, IReadOnlyList<ExportedGroupDto> Groups, IReadOnlyList<ExportedAnimalDto> Animals,
    IReadOnlyList<ExportedFeedingDto> Feedings, IReadOnlyList<ExportedReminderDto> Reminders,
    IReadOnlyList<ExportedDeviceDto> Devices)
{
    public static AccountExportDto From(AccountData data)
    {
        var user = data.Profile;
        var schedules = data.Schedules.ToLookup(s => s.AnimalId);
        return new AccountExportDto(
            data.ExportedAt, user.IdentitySubject, user.DisplayName, user.Language, user.Theme, user.TimeZone,
            Photo(user.PhotoId),
            data.Groups.Select(g => new ExportedGroupDto(g.Group.Name, g.Role)).ToList(),
            data.Animals.Select(a => new ExportedAnimalDto(
                a.Id, a.Name, a.SpeciesCode, a.BirthDate, a.Sex, a.Colors, a.Breed, a.Notes, a.MedicalNotes,
                a.GroupId is not null, Photo(a.PhotoId),
                a.Weights.OrderBy(w => w.MeasuredOn).Select(w => new ExportedWeightDto(w.MeasuredOn, w.Grams)).ToList(),
                schedules[a.Id].OrderBy(s => s.ValidFrom).Select(Schedule).ToList())).ToList(),
            data.Feedings.Select(f => new ExportedFeedingDto(
                f.AnimalId, f.Kind, f.Portion.FoodType, f.Portion.Amount, f.Portion.Unit, f.Notes, f.FedAt,
                f.RegisteredAt, f.DeletedAt, f.FedByUserId == user.Id, f.RegisteredByUserId == user.Id)).ToList(),
            data.Reminders.Select(r => new ExportedReminderDto(r.AnimalId, r.MinutesBefore, r.OverdueAfterMinutes)).ToList(),
            data.Devices.Select(d => new ExportedDeviceDto(new Uri(d.Endpoint).Host, d.SavedAt)).ToList());

        string? Photo(Guid? id) => id is { } known && data.Photos.TryGetValue(known, out var jpeg)
            ? $"data:image/jpeg;base64,{Convert.ToBase64String(jpeg)}"
            : null;

        ExportedScheduleDto Schedule(FeedingSchedule schedule) => new(
            schedule.ValidFrom, schedule.ValidUntil,
            schedule.Moments.OrderBy(m => m.Time).Select(m => new ExportedMomentDto(
                m.Days.ToDays(), m.Time, m.Portion.FoodType,
                m.Portion.Amount, m.Portion.Unit, m.Notes, m.AssignedUserId == user.Id)).ToList());
    }
}
