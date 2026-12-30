import { expect, test, type Page } from "@playwright/test";

const adminEmail = "admin@example.com";
const adminPassword = "1234567890";

async function loginAndOpenHome(page: Page) {
    await page.goto("/umbraco");
    await expect(page.locator('input[name="username"]')).toBeVisible();
    await page.locator('input[name="username"]').fill(adminEmail);
    await page.locator('input[name="password"]').fill(adminPassword);
    await page.getByRole("button", { name: "Login" }).click();

    await expect(page).toHaveURL(/\/umbraco\/section\/content/);
    await page.getByText("Home", { exact: true }).first().click();
    await expect(page).toHaveURL(/\/umbraco\/section\/content\/workspace\/document\/edit\//);
    await expect(page.locator("umb-property-editor-ui-extended-dropdown")).toHaveCount(2);
}

test("backoffice loads single and multiple extended dropdown editors", async ({ page }) => {
    await loginAndOpenHome(page);

    const multipleWrapper = page
        .locator("umb-property-editor-ui-extended-dropdown")
        .filter({ has: page.locator("umb-property-editor-ui-dropdown") });
    const singleWrapper = page
        .locator("umb-property-editor-ui-extended-dropdown")
        .filter({ has: page.locator("umb-property-editor-ui-single-dropdown") });

    await expect(multipleWrapper).toHaveCount(1);
    await expect(singleWrapper).toHaveCount(1);

    const multipleSelect = multipleWrapper.locator("select");
    await expect(multipleSelect).toHaveJSProperty("multiple", true);
    await expect(multipleSelect.locator("option")).toHaveText([
        "Earth",
        "Mars",
        "Jupiter",
        "Saturn",
        "Uranus",
        "Neptune",
        "Pluto"
    ]);
    await expect(multipleSelect.locator("option:checked")).toHaveText(["Mars"]);
    await expect(multipleWrapper).toHaveJSProperty("value", ["Mars"]);

    const singleInput = singleWrapper.locator("umb-input-dropdown-list");
    await expect(singleInput).toHaveCount(1);
    await expect(singleInput).toHaveJSProperty("value", "Potato");
    await expect(singleWrapper).toHaveJSProperty("value", ["Potato"]);
});

test("backoffice multiple extended dropdown updates its value when selection changes", async ({ page }) => {
    await loginAndOpenHome(page);

    const multipleWrapper = page
        .locator("umb-property-editor-ui-extended-dropdown")
        .filter({ has: page.locator("umb-property-editor-ui-dropdown") });
    const multipleSelect = multipleWrapper.locator("select");

    await multipleSelect.selectOption(["Mars", "Jupiter"]);

    await expect(multipleWrapper).toHaveJSProperty("value", ["Mars", "Jupiter"]);
    await expect(multipleSelect.locator("option:checked")).toHaveText(["Mars", "Jupiter"]);
});
