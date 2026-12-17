import { expect, test } from "@playwright/test";

test.describe("Tasks app (restored from fixtures/baseline)", () => {
  test("health sees fixture row count", async ({ request }) => {
    await expect
      .poll(async () => {
        const res = await request.get("/health");
        if (!res.ok())
          return { status: res.status(), ok: false, tasks: -1 };
        return await res.json();
      })
      .toMatchObject({ ok: true, tasks: 3 });
  });

  test("home page shows fixture tasks", async ({ page }) => {
    await page.goto("/");
    await expect(page.getByRole("heading", { name: "Tasks" })).toBeVisible();
    await expect(page.getByText("Fixture: Buy milk")).toBeVisible();
    await expect(page.getByText("Fixture: Reply to Alex")).toBeVisible();
    await expect(page.getByText("Fixture: Take out the trash")).toBeVisible();

    const doneRow = page.locator("li", { hasText: "Fixture: Reply to Alex" });
    await expect(doneRow).toHaveClass(/done/);
  });

  test("add / toggle / delete against restored state", async ({ page }) => {
    await page.goto("/");
    await expect(page.getByRole("heading", { name: "Tasks" })).toBeVisible();

    const title = `Playwright task ${Date.now()}`;
    await page.getByPlaceholder("New task").fill(title);
    await page.getByRole("button", { name: "Add" }).click();
    await expect(page.getByText(title)).toBeVisible();

    const row = page.locator("li", { hasText: title });
    await row.getByRole("button", { name: new RegExp(`Toggle ${title}`) }).click();
    await expect(row).toHaveClass(/done/);

    await row.getByRole("button", { name: "Delete" }).click();
    await expect(page.getByText(title)).toHaveCount(0);

    await expect(page.getByText("Fixture: Buy milk")).toBeVisible();
  });
});
