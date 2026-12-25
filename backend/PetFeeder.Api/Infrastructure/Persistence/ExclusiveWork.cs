using Microsoft.EntityFrameworkCore;

namespace PetFeeder.Api.Infrastructure.Persistence;

public static class ExclusiveWork
{
    public static async Task<T> ExclusivelyAsync<T>(
        this DbContext db, Func<Task<T>> work, CancellationToken cancellationToken)
    {
        // SQLite lets one writing transaction in at a time.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
