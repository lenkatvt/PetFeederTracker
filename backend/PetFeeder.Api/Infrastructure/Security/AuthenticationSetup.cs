using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace PetFeeder.Api.Infrastructure.Security;

public static class AuthenticationSetup
{
    /// <summary>
    /// Accepts access tokens of one OpenID Connect provider. Nothing here is specific to Keycloak:
    /// another provider only needs another issuer and audience in the configuration.
    /// </summary>
    public static void AddTokenAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var issuer = Required(configuration, "Auth:Issuer");
        var audience = Required(configuration, "Auth:Audience");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.Authority = issuer;

            // In a container the provider has another address than in the browser.
            if (configuration["Auth:MetadataAddress"] is { Length: > 0 } metadataAddress)
                options.MetadataAddress = metadataAddress;

            options.RequireHttpsMetadata = configuration.GetValue("Auth:RequireHttps", true);
            options.MapInboundClaims = false;
            options.TokenValidationParameters.ValidIssuer = issuer;
            options.TokenValidationParameters.ValidAudience = audience;
        });

        // Every endpoint needs a logged-in user, unless it says otherwise.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    }

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"The setting {key} is missing.");
}
