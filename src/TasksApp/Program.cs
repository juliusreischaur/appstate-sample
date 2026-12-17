using System.Net;
using System.Text;
using System.Text.Json;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connectionString = ResolveConnectionString(app.Environment.ContentRootPath);
await WaitForDbAsync(connectionString);

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", async () =>
{
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM tasks", conn);
    var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
    return Results.Json(new { ok = true, tasks = count });
});

app.MapGet("/", async (HttpContext http) =>
{
    var tasks = await ListTasksAsync(connectionString);
    http.Response.ContentType = "text/html; charset=utf-8";
    await http.Response.WriteAsync(RenderIndex(tasks));
});

app.MapPost("/tasks", async (HttpRequest request) =>
{
    var form = await request.ReadFormAsync();
    var title = (form["title"].ToString() ?? "").Trim();
    if (string.IsNullOrEmpty(title))
        return Results.BadRequest();

    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand("INSERT INTO tasks (title) VALUES (@title)", conn);
    cmd.Parameters.AddWithValue("title", title);
    await cmd.ExecuteNonQueryAsync();
    return Results.Redirect("/");
});

app.MapPost("/tasks/{id:int}/toggle", async (int id) =>
{
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand(
        "UPDATE tasks SET done = NOT done WHERE id = @id RETURNING id", conn);
    cmd.Parameters.AddWithValue("id", id);
    var result = await cmd.ExecuteScalarAsync();
    if (result is null)
        return Results.NotFound();
    return Results.Redirect("/");
});

app.MapPost("/tasks/{id:int}/delete", async (int id) =>
{
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand(
        "DELETE FROM tasks WHERE id = @id RETURNING id", conn);
    cmd.Parameters.AddWithValue("id", id);
    var result = await cmd.ExecuteScalarAsync();
    if (result is null)
        return Results.NotFound();
    return Results.Redirect("/");
});

app.Run();

static string ResolveConnectionString(string contentRoot)
{
    var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
    if (!string.IsNullOrWhiteSpace(databaseUrl))
        return databaseUrl.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            ? ConvertDatabaseUrl(databaseUrl)
            : databaseUrl;

    // Prefer appstate.json next to the sample repo root (two levels up from src/TasksApp).
    foreach (var dir in new[]
             {
                 Path.GetFullPath(Path.Combine(contentRoot, "..", "..")),
                 Directory.GetCurrentDirectory(),
                 contentRoot
             })
    {
        var path = Path.Combine(dir, "appstate.json");
        if (!File.Exists(path))
            continue;
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        if (doc.RootElement.TryGetProperty("connectionString", out var cs))
            return cs.GetString()
                   ?? "Host=localhost;Port=5432;Database=appstate;Username=app;Password=app";
    }

    return "Host=localhost;Port=5432;Database=appstate;Username=app;Password=app";
}

static string ConvertDatabaseUrl(string url)
{
    // postgresql://user:pass@host:port/db
    var uri = new Uri(url);
    var userInfo = uri.UserInfo.Split(':', 2);
    var user = Uri.UnescapeDataString(userInfo[0]);
    var pass = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
    var db = uri.AbsolutePath.Trim('/');
    return $"Host={uri.Host};Port={(uri.Port > 0 ? uri.Port : 5432)};Database={db};Username={user};Password={pass}";
}

static async Task WaitForDbAsync(string connectionString)
{
    for (var i = 0; i < 30; i++)
    {
        try
        {
            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT 1", conn);
            await cmd.ExecuteScalarAsync();
            return;
        }
        catch (NpgsqlException)
        {
            await Task.Delay(1000);
        }
    }

    throw new InvalidOperationException($"Postgres did not become ready for {connectionString}");
}

static async Task<IReadOnlyList<TaskRow>> ListTasksAsync(string connectionString)
{
    var list = new List<TaskRow>();
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand(
        "SELECT id, title, done FROM tasks ORDER BY done, id", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new TaskRow(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetBoolean(2)));
    }

    return list;
}

static string RenderIndex(IReadOnlyList<TaskRow> tasks)
{
    var sb = new StringBuilder();
    sb.Append("""
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>Tasks</title>
  <link rel="stylesheet" href="/style.css">
</head>
<body>
  <main>
    <h1>Tasks</h1>
    <form method="post" action="/tasks">
      <input name="title" required maxlength="200" placeholder="New task" autofocus>
      <button type="submit">Add</button>
    </form>
    <ul>
""");

    if (tasks.Count == 0)
    {
        sb.Append("""<li class="empty">No tasks.</li>""");
    }
    else
    {
        foreach (var task in tasks)
        {
            var doneClass = task.Done ? " class=\"done\"" : "";
            var mark = task.Done ? "✓" : "○";
            var title = WebUtility.HtmlEncode(task.Title);
            sb.Append($"""
      <li{doneClass}>
        <form method="post" action="/tasks/{task.Id}/toggle">
          <button type="submit" aria-label="Toggle {title}">{mark}</button>
        </form>
        <span>{title}</span>
        <form method="post" action="/tasks/{task.Id}/delete">
          <button type="submit">Delete</button>
        </form>
      </li>
""");
        }
    }

    sb.Append("""
    </ul>
  </main>
</body>
</html>
""");
    return sb.ToString();
}

internal sealed record TaskRow(int Id, string Title, bool Done);
