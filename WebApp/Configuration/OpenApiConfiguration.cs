using Base.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace WebApp.Configuration;

public static class OpenApiConfiguration
{
    private const string BearerScheme = "Bearer";

    // Only the REST API is documented (not the Razor pages): every operation needs a Keycloak bearer token for the
    // API client, and the operation description names the permission it requires.
    public static IServiceCollection AddApiOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.ShouldInclude = description => description.RelativePath?.StartsWith("api/") == true;
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Keycloak access token (realm tictactwo) with audience tictactwo-api; permissions are " +
                                  "read from resource_access.tictactwo-api.roles."
                };
                document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(BearerScheme, document)] = [] }];
                return Task.CompletedTask;
            });
            options.AddOperationTransformer((operation, context, _) =>
            {
                var permissions = context.Description.ActionDescriptor.EndpointMetadata
                    .OfType<RequirePermissionAttribute>()
                    .Select(attribute => PermissionPolicyNames.TryParse(attribute.Policy, out var permission) ? permission : null)
                    .OfType<string>()
                    .ToList();
                operation.Description = permissions.Count == 0
                    ? "Requires a valid token; no permission."
                    : $"Requires permission: {string.Join(", ", permissions)}.";
                return Task.CompletedTask;
            });
        });
        return services;
    }
}
