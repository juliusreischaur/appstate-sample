import { execFileSync } from "node:child_process";
import path from "node:path";

/**
 * Restore fixtures/baseline via the AppState NuGet package
 * (e2e/LoadFixture → PackageReference AppState), not the CLI tool.
 */
export default function globalSetup() {
  const root = path.resolve(__dirname, "..");
  execFileSync(
    "dotnet",
    ["run", "--project", "e2e/LoadFixture", "--no-launch-profile"],
    {
      cwd: root,
      stdio: "inherit",
      env: process.env,
    },
  );
}
