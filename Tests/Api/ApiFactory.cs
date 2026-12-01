using System.Net.Http.Headers;
using System.Text;
using DAL;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Testcontainers.PostgreSql;

namespace Tests.Api;

/// <summary>
/// The real app against a throwaway Postgres. Only the bearer handler's issuer and signing key are replaced so tests
/// can sign their own tokens; audience, claims mapping and permission reading are the production setup.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Issuer = "https://keycloak.test/realms/tictactwo";
    public const string ApiClient = "tictactwo-api";

    public static readonly string[] PlayerPermissions =
    [
        "games.view", "games.create", "games.play", "configurations.create", "configurations.edit",
        "configurations.delete"
    ];

    public static readonly string[] AdminPermissions = [.. PlayerPermissions, "games.view-all"];

    private static readonly SymmetricSecurityKey SigningKey =
        new(Encoding.UTF8.GetBytes("tictactwo-integration-test-signing-key-0123456789"));

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        Environment.SetEnvironmentVariable("DATABASE_CONNECTION_STRING", _database.GetConnectionString());
        Environment.SetEnvironmentVariable("KEYCLOAK_AUTHORITY", Issuer);
        Environment.SetEnvironmentVariable("KEYCLOAK_CLIENT_ID", "tictactwo-web");
        Environment.SetEnvironmentVariable("KEYCLOAK_CLIENT_SECRET", "test-secret");
        Environment.SetEnvironmentVariable("KEYCLOAK_AUDIENCE", ApiClient);
        Environment.SetEnvironmentVariable("RATE_LIMIT_PERMIT_LIMIT", "100000");
        Environment.SetEnvironmentVariable("RATE_LIMIT_WINDOW_SECONDS", "60");

        await using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_database.GetConnectionString()).Options);
        await context.Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                configuration.SigningKeys.Add(SigningKey);
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            }));
    }

    public static string Token(Guid sub, string name, IEnumerable<string> permissions, string audience = ApiClient) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Expires = DateTime.UtcNow.AddMinutes(10),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = sub.ToString(),
                ["name"] = name,
                ["resource_access"] = new Dictionary<string, object>
                {
                    [ApiClient] = new Dictionary<string, object> { ["roles"] = permissions.ToArray() }
                }
            },
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256)
        });

    public HttpClient ClientFor(Guid sub, string name, IEnumerable<string> permissions)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(sub, name, permissions));
        return client;
    }
}
