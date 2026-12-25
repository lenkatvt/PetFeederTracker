using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PetFeeder.Api.Controllers;
using PetFeeder.Api.Domain.Users;
using PetFeeder.Api.Infrastructure.Persistence;
using PetFeeder.Api.Infrastructure.Security;
using PetFeeder.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddTokenAuthentication(builder.Configuration);
builder.Services.AddDbContext<PetFeederDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Database")));
builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
builder.Services.AddScoped<ProfileService>();

var app = builder.Build();

// Safe because only one instance of the API uses the SQLite file.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<PetFeederDbContext>().Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
