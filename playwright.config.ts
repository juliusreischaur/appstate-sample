import { defineConfig, devices } from "@playwright/test";

const port = process.env.PORT || "5055";
const baseURL = `http://127.0.0.1:${port}`;

export default defineConfig({
  testDir: "./e2e",
  globalSetup: "./e2e/global-setup.ts",
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: 0,
  workers: 1,
  reporter: "list",
  use: {
    baseURL,
    trace: "on-first-retry",
  },
  projects: [
    {
      name: "chromium",
      use: { ...devices["Desktop Chrome"] },
    },
  ],
  webServer: {
    command: `dotnet run --project src/TasksApp --urls http://0.0.0.0:${port};http://[::]:${port}`,
    url: `${baseURL}/health`,
    reuseExistingServer: !process.env.CI,
    timeout: 120_000,
    cwd: __dirname,
    env: {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: "Development",
      DATABASE_URL:
        process.env.DATABASE_URL ||
        "postgresql://app:app@localhost:5432/appstate",
    },
  },
});
