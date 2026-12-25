using System.Security.Claims;
using PetFeeder.Api.Services;

namespace PetFeeder.Api.Controllers;

public static class CallerExtensions
{
    public static CallerIdentity ToCaller(this ClaimsPrincipal user)
    {
        var subject = user.FindFirstValue("sub")
            ?? throw new InvalidOperationException("The access token has no sub claim.");
        return new CallerIdentity(subject, user.FindFirstValue("preferred_username") ?? "?");
    }
}
