using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Domain.Reminders;
using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Api.Infrastructure.Persistence;

public class PetFeederDbContext(DbContextOptions<PetFeederDbContext> options) : DbContext(options)
{
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Animal> Animals => Set<Animal>();
    public DbSet<FeedingSchedule> FeedingSchedules => Set<FeedingSchedule>();
    public DbSet<FeedingRecord> FeedingRecords => Set<FeedingRecord>();
    public DbSet<ReminderSetting> ReminderSettings => Set<ReminderSetting>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<SentReminder> SentReminders => Set<SentReminder>();

    protected override void ConfigureConventions(ModelConfigurationBuilder conventions)
    {
        // SQLite stores no time zone, so a moment read back must be marked as UTC again.
        conventions.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

        // Readable in the database, and safe when the order of an enum changes.
        conventions.Properties<Language>().HaveConversion<string>().HaveMaxLength(20);
        conventions.Properties<Theme>().HaveConversion<string>().HaveMaxLength(20);
        conventions.Properties<GroupRole>().HaveConversion<string>().HaveMaxLength(20);
        conventions.Properties<Sex>().HaveConversion<string>().HaveMaxLength(20);
        conventions.Properties<FoodUnit>().HaveConversion<string>().HaveMaxLength(20);
        conventions.Properties<ReminderKind>().HaveConversion<string>().HaveMaxLength(20);
        conventions.Properties<FeedingKind>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every id is made in the domain. Without this, EF takes a new child for an existing one.
        model.Entity<UserProfile>(user =>
        {
            user.Property(u => u.Id).ValueGeneratedNever();
            user.Property(u => u.IdentitySubject).HasMaxLength(255);
            user.HasIndex(u => u.IdentitySubject).IsUnique();
            user.Property(u => u.DisplayName).HasMaxLength(UserProfile.DisplayNameMaxLength);
            user.Property(u => u.TimeZone).HasMaxLength(100);
        });

        model.Entity<Group>(group =>
        {
            group.Property(g => g.Id).ValueGeneratedNever();
            group.Property(g => g.Name).HasMaxLength(Group.NameMaxLength);
            group.Property(g => g.TimeZone).HasMaxLength(100);
            group.HasMany(g => g.Memberships).WithOne().HasForeignKey(m => m.GroupId);
            group.HasMany(g => g.Invitations).WithOne().HasForeignKey(i => i.GroupId);
        });

        model.Entity<GroupInvitation>(invitation =>
        {
            invitation.HasKey(i => i.TokenHash);
            invitation.Property(i => i.TokenHash).HasMaxLength(64);
        });

        model.Entity<GroupMembership>(membership =>
        {
            membership.HasKey(m => new { m.GroupId, m.UserId });
            membership.HasOne<UserProfile>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Animal>(animal =>
        {
            animal.Property(a => a.Id).ValueGeneratedNever();
            animal.Property(a => a.Name).HasMaxLength(Animal.NameMaxLength);
            animal.Property(a => a.SpeciesCode).HasMaxLength(Animal.ShortTextMaxLength);
            animal.Property(a => a.Colors).HasMaxLength(Animal.ShortTextMaxLength);
            animal.Property(a => a.Breed).HasMaxLength(Animal.ShortTextMaxLength);
            animal.Property(a => a.Notes).HasMaxLength(Animal.NotesMaxLength);
            animal.Property(a => a.MedicalNotes).HasMaxLength(Animal.NotesMaxLength);
            animal.Ignore(a => a.CurrentWeight);
            animal.HasOne<UserProfile>().WithMany().HasForeignKey(a => a.OwnerId).OnDelete(DeleteBehavior.Restrict);
            animal.HasOne<Group>().WithMany().HasForeignKey(a => a.GroupId).OnDelete(DeleteBehavior.Restrict);
            animal.HasMany(a => a.Weights).WithOne().HasForeignKey(w => w.AnimalId);
        });

        model.Entity<WeightMeasurement>(weight =>
        {
            weight.Property(w => w.Id).ValueGeneratedNever();
            weight.HasIndex(w => new { w.AnimalId, w.MeasuredOn });
        });

        model.Entity<FeedingSchedule>(schedule =>
        {
            schedule.Property(s => s.Id).ValueGeneratedNever();
            schedule.HasOne<Animal>().WithMany().HasForeignKey(s => s.AnimalId);
            schedule.HasMany(s => s.Moments).WithOne().HasForeignKey(m => m.ScheduleId);

            // An animal has at most one current schedule.
            schedule.HasIndex(s => s.AnimalId).IsUnique().HasFilter("\"ValidUntil\" IS NULL");
        });

        model.Entity<FeedingMoment>(moment =>
        {
            moment.Property(m => m.Id).ValueGeneratedNever();
            moment.ComplexProperty(m => m.Portion, ConfigurePortion);
            moment.Property(m => m.Notes).HasMaxLength(FeedingSchedule.NotesMaxLength);
            moment.HasOne<UserProfile>().WithMany().HasForeignKey(m => m.AssignedUserId).OnDelete(DeleteBehavior.SetNull);
        });

        model.Entity<FeedingRecord>(record =>
        {
            record.Property(r => r.Id).ValueGeneratedNever();
            record.ComplexProperty(r => r.Portion, ConfigurePortion);
            record.Property(r => r.Notes).HasMaxLength(FeedingSchedule.NotesMaxLength);
            record.HasOne<Animal>().WithMany().HasForeignKey(r => r.AnimalId);
            record.HasOne<FeedingMoment>().WithMany().HasForeignKey(r => r.FeedingMomentId).OnDelete(DeleteBehavior.SetNull);
            record.HasOne<UserProfile>().WithMany().HasForeignKey(r => r.FedByUserId).OnDelete(DeleteBehavior.SetNull);
            record.HasOne<UserProfile>().WithMany().HasForeignKey(r => r.RegisteredByUserId).OnDelete(DeleteBehavior.SetNull);
            record.HasIndex(r => new { r.AnimalId, r.FedAt });
        });

        model.Entity<ReminderSetting>(setting =>
        {
            setting.HasKey(s => new { s.UserId, s.AnimalId });
            setting.HasOne<UserProfile>().WithMany().HasForeignKey(s => s.UserId);
            setting.HasOne<Animal>().WithMany().HasForeignKey(s => s.AnimalId);
        });

        model.Entity<PushSubscription>(subscription =>
        {
            subscription.HasKey(s => s.Endpoint);
            subscription.Property(s => s.Endpoint).HasMaxLength(PushSubscription.EndpointMaxLength);
            subscription.Property(s => s.PublicKey).HasMaxLength(200);
            subscription.Property(s => s.AuthSecret).HasMaxLength(200);
            subscription.HasOne<UserProfile>().WithMany().HasForeignKey(s => s.UserId);
        });

        model.Entity<SentReminder>(sent =>
        {
            sent.HasKey(s => new { s.UserId, s.AnimalId, s.PlannedAt, s.Kind });
            sent.HasOne<UserProfile>().WithMany().HasForeignKey(s => s.UserId);
            sent.HasOne<Animal>().WithMany().HasForeignKey(s => s.AnimalId);
        });
    }

    private static void ConfigurePortion(ComplexPropertyBuilder<Portion> portion)
    {
        portion.Property(p => p.FoodType).HasColumnName("FoodType").HasMaxLength(Portion.FoodTypeMaxLength);
        portion.Property(p => p.Amount).HasColumnName("Amount");
        portion.Property(p => p.Unit).HasColumnName("Unit");
    }

    private class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value.ToUniversalTime(),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
