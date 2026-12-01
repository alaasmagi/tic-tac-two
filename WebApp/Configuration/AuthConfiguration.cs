using Base.Authorization;
using Base.Keycloak.Authentication;

namespace WebApp.Configuration;

public static class AuthConfiguration
{
    // Razor pages sign in with the web client (OIDC + cookie); the API accepts bearer tokens for the API client.
    // Permissions live on the API client for both, per the auth contract.
    public static IServiceCollection AddKeycloakAuthentication(this IServiceCollection services)
    {
        var apiClientId = RequiredEnvironment.Get("KEYCLOAK_AUDIENCE");
        var keycloak = new KeycloakOptions
        {
            Authority = RequiredEnvironment.Get("KEYCLOAK_AUTHORITY"),
            ClientId = RequiredEnvironment.Get("KEYCLOAK_CLIENT_ID"),
            ClientSecret = RequiredEnvironment.Get("KEYCLOAK_CLIENT_SECRET"),
            Audience = apiClientId,
            PermissionClientId = apiClientId
        };

        services.AddKeycloakOidc(keycloak).AddKeycloakJwtBearer(keycloak);
        services.AddPermissionAuthorization();
        return services;
    }
}
