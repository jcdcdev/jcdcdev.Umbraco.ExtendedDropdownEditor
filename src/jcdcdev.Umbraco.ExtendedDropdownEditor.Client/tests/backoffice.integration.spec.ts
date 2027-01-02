import { mkdir } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test, type Locator, type Page, type TestInfo } from "@playwright/test";

const adminEmail = "admin@example.com";
const adminPassword = "1234567890";
const screenshotsDir = path.resolve(
    path.dirname(fileURLToPath(import.meta.url)),
    "..",
    "test-results",
    "screenshots"
);

async function attachScreenshot(testInfo: TestInfo, name: string, filePath: string) {
    await testInfo.attach(name, { path: filePath, contentType: "image/png" });
}

async function capturePageScreenshot(page: Page, testInfo: TestInfo, name: string) {
    await mkdir(screenshotsDir, { recursive: true });
    const filePath = path.join(screenshotsDir, `${name}.png`);
    await page.screenshot({ path: filePath, fullPage: true });
    await attachScreenshot(testInfo, name, filePath);
}

async function captureElementScreenshot(locator: Locator, testInfo: TestInfo, name: string) {
    await mkdir(screenshotsDir, { recursive: true });
    const filePath = path.join(screenshotsDir, `${name}.png`);
    await locator.screenshot({ path: filePath });
    await attachScreenshot(testInfo, name, filePath);
}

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

test("backoffice loads single and multiple extended dropdown editors", async ({ page }, testInfo) => {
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

    await multipleWrapper.scrollIntoViewIfNeeded();
    await capturePageScreenshot(page, testInfo, "backoffice-home-content");
    await captureElementScreenshot(multipleWrapper, testInfo, "extended-dropdown-multiple");
    await captureElementScreenshot(singleWrapper, testInfo, "extended-dropdown-single");
});

test("backoffice multiple extended dropdown updates its value when selection changes", async ({ page }, testInfo) => {
    await loginAndOpenHome(page);

    const multipleWrapper = page
        .locator("umb-property-editor-ui-extended-dropdown")
        .filter({ has: page.locator("umb-property-editor-ui-dropdown") });
    const multipleSelect = multipleWrapper.locator("select");

    await multipleSelect.selectOption(["Mars", "Jupiter"]);

    await expect(multipleWrapper).toHaveJSProperty("value", ["Mars", "Jupiter"]);
    await expect(multipleSelect.locator("option:checked")).toHaveText(["Mars", "Jupiter"]);

    await multipleWrapper.scrollIntoViewIfNeeded();
    await captureElementScreenshot(multipleWrapper, testInfo, "extended-dropdown-multiple-updated");
    await capturePageScreenshot(page, testInfo, "backoffice-multiple-updated");
});
