using WebApp.Configuration;
using WebApp.Middleware;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPersistence();
builder.Services.AddApplicationServices();
builder.Services.AddWebMappers();
builder.Services.AddKeycloakAuthentication();
builder.Services.AddApi();
builder.Services.AddApiOpenApi();

builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddSession();
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AllowAnonymousToPage("/Privacy");
    options.Conventions.AllowAnonymousToPage("/Rules");
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
} else {
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseApiProblemDetails();
app.UseHttpsRedirection();
app.MapStaticAssets().AllowAnonymous();

app.UseSession();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseMiddleware<AppUserSyncMiddleware>();

app.MapOpenApi().AllowAnonymous();
app.MapControllers();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();

// Lets the integration tests host the app (WebApplicationFactory<Program>).
public partial class Program;
