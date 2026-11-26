using GymManager.Components;
using GymManager.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));

SQLitePCL.Batteries_V2.Init();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddDbContextFactory<GymDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("GymDatabase")
        ?? "Data Source=App_Data/gymmanager.db"));
builder.Services.AddScoped<GymService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await GymSeeder.InitializeAsync(app.Services.GetRequiredService<IDbContextFactory<GymDbContext>>());

app.Run();
