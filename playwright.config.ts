import { defineConfig, devices } from "@playwright/test";
import path from "node:path";

const port = process.env.PORT || "5055";
const baseURL = `http://127.0.0.1:${port}`;
const python = process.env.PYTHON || path.join(__dirname, ".venv", "Scripts", "python.exe");

export default defineConfig({
  testDir: "./e2e",
  globalSetup: "./e2e/global-setup.ts",
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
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
    command: `"${python}" -m app`,
    url: `${baseURL}/health`,
    reuseExistingServer: !process.env.CI,
    timeout: 120_000,
    env: {
      ...process.env,
      PORT: port,
      DATABASE_URL:
        process.env.DATABASE_URL ||
        "postgresql://app:app@localhost:5432/appstate",
    },
  },
});
