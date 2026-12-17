import { execFileSync } from "node:child_process";
import path from "node:path";

/**
 * Restore the committed pg_dump custom-format snapshot with the appstate tool
 * before any Playwright tests run.
 */
export default function globalSetup() {
  const root = path.resolve(__dirname, "..");
  const fixture = path.join(root, "fixtures", "baseline");
  execFileSync("dotnet", ["appstate", "load", fixture], {
    cwd: root,
    stdio: "inherit",
    env: process.env,
  });
}
