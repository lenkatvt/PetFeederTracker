using PetFeeder.Api.Services;

namespace PetFeeder.Api.Infrastructure.Push;

/// <summary>Looks every minute whether someone must be reminded.</summary>
public class ReminderClock(IServiceScopeFactory scopes, TimeProvider time, ILogger<ReminderClock> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<DueReminderService>().SendDueAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The next minute is a new chance. Without this, one error would stop the whole API.
                logger.LogError(exception, "Sending reminders failed.");
            }
        }
    }
}
