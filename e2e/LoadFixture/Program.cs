// Restores fixtures/baseline via the AppState NuGet package (not the CLI tool).
// Run from the sample repo root so appstate.json / DATABASE_URL resolve correctly.

var root = FindSampleRoot();
Directory.SetCurrentDirectory(root);

var fixture = Path.GetFullPath(Path.Combine(root, "fixtures", "baseline"));
if (!File.Exists(fixture))
    throw new FileNotFoundException($"Missing fixture: {fixture}");

var result = await AppState.LoadAsync(fixture);
Console.WriteLine($"{result.Verb} {Path.GetRelativePath(root, result.FilePath).Replace('\\', '/')}");
return 0;

static string FindSampleRoot()
{
    // Prefer cwd when already at the sample root (Playwright globalSetup).
    if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "fixtures", "baseline")))
        return Path.GetFullPath(Directory.GetCurrentDirectory());

    // Fallback: e2e/LoadFixture → sample root
    var fromProject = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    if (File.Exists(Path.Combine(fromProject, "fixtures", "baseline")))
        return fromProject;

    throw new DirectoryNotFoundException("Could not find appstate-sample root (fixtures/baseline).");
}
