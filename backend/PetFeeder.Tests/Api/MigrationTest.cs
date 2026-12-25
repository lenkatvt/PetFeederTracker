using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PetFeeder.Api.Infrastructure.Persistence;

namespace PetFeeder.Tests.Api;

/// <summary>Updating the app must keep what is already in the database.</summary>
public class MigrationTest
{
    [Fact]
    public async Task Update_WhenThereAreFeedings_ThenKeepsThemAndWhoRegisteredThem()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new PetFeederDbContext(
            new DbContextOptionsBuilder<PetFeederDbContext>().UseSqlite(connection).Options);
        await db.GetService<IMigrator>().MigrateAsync("Initial");
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "UserProfiles" ("Id", "IdentitySubject", "DisplayName", "Language", "Theme", "TimeZone")
            VALUES ('019B0000-0000-7000-8000-000000000001', 'bob', 'bob', 'Dutch', 'System', 'Europe/Brussels');
            INSERT INTO "Animals" ("Id", "OwnerId", "Name", "SpeciesCode", "Sex")
            VALUES ('019B0000-0000-7000-8000-000000000002', '019B0000-0000-7000-8000-000000000001', 'Max', 'dog', 'Male');
            INSERT INTO "FeedingRecords"
                ("Id", "AnimalId", "Kind", "FedByUserId", "FedAt", "RegisteredAt", "FoodType", "Amount", "Unit")
            VALUES ('019B0000-0000-7000-8000-000000000003', '019B0000-0000-7000-8000-000000000002', 'Meal',
                '019B0000-0000-7000-8000-000000000001', '2026-12-25 12:00:00', '2026-12-25 12:00:00', 'Kibble', '60.0', 'Gram');
            """);

        await db.Database.MigrateAsync();

        var feeding = await db.FeedingRecords.SingleAsync();
        Assert.Equal(60m, feeding.Portion.Amount);
        Assert.NotNull(feeding.RegisteredByUserId);
        Assert.Equal(feeding.FedByUserId, feeding.RegisteredByUserId);
    }
}
