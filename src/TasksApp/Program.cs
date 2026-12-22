using MudBlazor.Services;
using TasksApp.Components;
using TasksApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddMudServices();
builder.Services.AddSingleton<TaskStore>();

var app = builder.Build();

var store = app.Services.GetRequiredService<TaskStore>();
await store.WaitForDbAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

// HTTP only — no HTTPS redirection (browsers otherwise fail on :5055).
app.UseStaticFiles(); // serve NuGet static web assets (_content/MudBlazor/...)
app.UseAntiforgery();
app.MapStaticAssets();

app.MapGet("/health", async (TaskStore tasks) =>
{
    var count = await tasks.CountAsync();
    return Results.Json(new { ok = true, tasks = count });
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
