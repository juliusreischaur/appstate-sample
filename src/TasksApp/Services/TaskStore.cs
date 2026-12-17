using System.Text.Json;
using Npgsql;

namespace TasksApp.Services;

public sealed class TaskStore
{
    private readonly string _connectionString;

    public TaskStore(IConfiguration configuration, IHostEnvironment env)
    {
        _connectionString = ResolveConnectionString(env.ContentRootPath, configuration);
    }

    public string ConnectionString => _connectionString;

    public async Task WaitForDbAsync(CancellationToken cancellationToken = default)
    {
        for (var i = 0; i < 30; i++)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync(cancellationToken);
                await using var cmd = new NpgsqlCommand("SELECT 1", conn);
                await cmd.ExecuteScalarAsync(cancellationToken);
                return;
            }
            catch (NpgsqlException)
            {
                await Task.Delay(1000, cancellationToken);
            }
        }

        throw new InvalidOperationException($"Postgres did not become ready for {_connectionString}");
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM tasks", conn);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<IReadOnlyList<TaskItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<TaskItem>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = new NpgsqlCommand(
            "SELECT id, title, done FROM tasks ORDER BY done, id", conn);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new TaskItem(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetBoolean(2)));
        }

        return list;
    }

    public async Task AddAsync(string title, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO tasks (title) VALUES (@title)", conn);
        cmd.Parameters.AddWithValue("title", title);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> ToggleAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = new NpgsqlCommand(
            "UPDATE tasks SET done = NOT done WHERE id = @id RETURNING id", conn);
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteScalarAsync(cancellationToken) is not null;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = new NpgsqlCommand(
            "DELETE FROM tasks WHERE id = @id RETURNING id", conn);
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteScalarAsync(cancellationToken) is not null;
    }

    private static string ResolveConnectionString(string contentRoot, IConfiguration configuration)
    {
        var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (!string.IsNullOrWhiteSpace(databaseUrl))
        {
            return databaseUrl.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
                   || databaseUrl.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
                ? ConvertDatabaseUrl(databaseUrl)
                : databaseUrl;
        }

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
            if (doc.RootElement.TryGetProperty("connectionString", out var cs) &&
                cs.GetString() is { Length: > 0 } value)
                return value;
        }

        return configuration.GetConnectionString("Default")
               ?? "Host=localhost;Port=5432;Database=appstate;Username=app;Password=app";
    }

    private static string ConvertDatabaseUrl(string url)
    {
        var uri = new Uri(url);
        var userInfo = uri.UserInfo.Split(':', 2);
        var user = Uri.UnescapeDataString(userInfo[0]);
        var pass = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
        var db = uri.AbsolutePath.Trim('/');
        return $"Host={uri.Host};Port={(uri.IsDefaultPort ? 5432 : uri.Port)};Database={db};Username={user};Password={pass}";
    }
}
