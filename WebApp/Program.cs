using WebApp.Configuration;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPersistence();
builder.Services.AddApplicationServices();
builder.Services.AddWebMappers();

builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddSession();
builder.Services.AddRazorPages();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
} else {
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.MapStaticAssets();

app.UseSession();

app.UseRouting();

app.UseAuthorization();

app.MapRazorPages()
    .WithStaticAssets();

app.Run();
