using System.Diagnostics;
using System.Text.RegularExpressions;
using AppState;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace TasksApp.E2E;

[NonParallelizable]
public class TasksTests : PageTest
{
    private const string BaseUrl = "http://127.0.0.1:5056";
    private static Process? _app;

    static TasksTests()
    {
        // Playwright opens a real browser window when this is 1.
        Environment.SetEnvironmentVariable("HEADED", "1");
    }

    [OneTimeSetUp]
    public async Task StartApp()
    {
        var root = FindRoot();
        Directory.SetCurrentDirectory(root);
        Environment.SetEnvironmentVariable("DATABASE_URL", null);
        await State.Load(Path.Combine(root, "fixtures", "baseline"));

        var host = Path.Combine(root, "src", "TasksApp", "bin", "test-host");
        var build = Start("dotnet", root, "build", Path.Combine(root, "src", "TasksApp"), "-o", host, "-v", "q");
        await build.WaitForExitAsync();
        if (build.ExitCode != 0)
            throw new InvalidOperationException("Could not build the sample app.");

        _app = Start("dotnet", root, Path.Combine(host, "TasksApp.dll"), "--urls", BaseUrl);

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if ((await http.GetAsync($"{BaseUrl}/health")).IsSuccessStatusCode)
                    return;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
            }

            await Task.Delay(200);
        }

        throw new TimeoutException("The sample app did not start.");
    }

    [OneTimeTearDown]
    public void StopApp()
    {
        if (_app is { HasExited: false })
            _app.Kill(entireProcessTree: true);
        _app?.Dispose();
    }

    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = BaseUrl,
    };

    [Test]
    public async Task ShowsTheSavedTasks()
    {
        await Page.GotoAsync("/");
        await Expect(Page.GetByText("Fixture: Buy milk")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Fixture: Take out the trash")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Fixture: Reply to Alex")).ToBeVisibleAsync();
    }

    [Test]
    public async Task ShowsTheFinishedTask()
    {
        await Page.GotoAsync("/");
        await Expect(Page.Locator("li", new() { HasText = "Fixture: Reply to Alex" })).ToHaveClassAsync(new Regex("done"));
    }

    private static Process Start(string fileName, string workingDirectory, params string[] args)
    {
        var info = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
        };
        info.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        foreach (var arg in args)
            info.ArgumentList.Add(arg);
        return Process.Start(info) ?? throw new InvalidOperationException($"Could not start {fileName}.");
    }

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "fixtures", "baseline")))
                return dir.FullName;
        }

        throw new DirectoryNotFoundException("Could not find the sample root.");
    }
}
