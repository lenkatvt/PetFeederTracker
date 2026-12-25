using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PetFeeder.Api.Controllers;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Domain.Reminders;
using PetFeeder.Api.Domain.Users;
using PetFeeder.Api.Infrastructure.Content;
using PetFeeder.Api.Infrastructure.Persistence;
using PetFeeder.Api.Infrastructure.Photos;
using PetFeeder.Api.Infrastructure.Push;
using PetFeeder.Api.Infrastructure.Security;
using PetFeeder.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddTokenAuthentication(builder.Configuration);
builder.Services.AddUserRateLimit(builder.Configuration.GetValue("RateLimit:RequestsPerMinute", 300));
builder.Services.AddDbContext<PetFeederDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Database")));
builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
builder.Services.AddScoped<IAnimalRepository, AnimalRepository>();
builder.Services.AddScoped<IGroupRepository, GroupRepository>();
builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();
builder.Services.AddScoped<IFeedingRepository, FeedingRepository>();
builder.Services.AddScoped<IReminderRepository, ReminderRepository>();
builder.Services.AddSingleton(new FeedingRules(
    builder.Configuration.GetValue("Feeding:CompletedPercent", 90),
    builder.Configuration.GetValue("Feeding:SoonMinutes", 60),
    builder.Configuration.GetValue("Feeding:RepeatMinutes", 60)));
builder.Services.AddSingleton<ISpeciesCatalog>(JsonSpeciesCatalog.Load(
    Path.Combine(builder.Environment.ContentRootPath, "Content", "species")));
builder.Services.AddSingleton<IPhotoStore>(new FilePhotoStore(Path.Combine(
    builder.Environment.ContentRootPath, builder.Configuration["Photos:Directory"] ?? "photos")));
builder.Services.AddSingleton(_ => PushKeys.LoadOrCreate(Path.Combine(
    builder.Environment.ContentRootPath, builder.Configuration["Push:KeyFile"] ?? "push-keys.json")));
builder.Services.AddSingleton(new PushOptions(
    builder.Configuration["Push:Subject"] ?? "mailto:admin@example.com",
    builder.Configuration.GetSection("Push:Hosts").Get<string[]>() ?? []));
builder.Services.AddSingleton<IPushSender>(services => new WebPushSender(
    services.GetRequiredService<PushKeys>(), services.GetRequiredService<PushOptions>(),
    services.GetRequiredService<ILogger<WebPushSender>>()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ProfileService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<AnimalService>();
builder.Services.AddScoped<GroupService>();
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<FeedingDayReader>();
builder.Services.AddScoped<FeedingService>();
builder.Services.AddScoped<ReminderService>();
builder.Services.AddScoped<DueReminderService>();
builder.Services.AddHostedService<ReminderClock>();

var app = builder.Build();

// Safe because only one instance of the API uses the SQLite file.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<PetFeederDbContext>().Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.Run();
