import { defineConfig, devices } from "@playwright/test";

const baseURL = "https://localhost:44363";

export default defineConfig({
    testDir: "./tests",
    testMatch: "**/*.integration.spec.ts",
    outputDir: "./test-results",
    timeout: 90_000,
    expect: { timeout: 15_000 },
    fullyParallel: false,
    forbidOnly: !!process.env.CI,
    retries: 0,
    workers: 1,
    reporter: [["list"]],
    use: {
        baseURL,
        ignoreHTTPSErrors: true,
        headless: true,
        viewport: { width: 1600, height: 1100 },
        screenshot: "only-on-failure",
        trace: "retain-on-failure"
    },
    projects: [
        {
            name: "chromium",
            use: { ...devices["Desktop Chrome"] }
        }
    ],
    webServer: {
        command:
            "dotnet run --project ../jcdcdev.Umbraco.ExtendedDropdownEditor.TestSite/jcdcdev.Umbraco.ExtendedDropdownEditor.TestSite.csproj --no-launch-profile --urls " +
            baseURL,
        url: `${baseURL}/umbraco`,
        ignoreHTTPSErrors: true,
        reuseExistingServer: !process.env.CI,
        timeout: 180_000,
        env: {
            ...(process.env as Record<string, string>),
            ASPNETCORE_ENVIRONMENT: "Development"
        }
    }
});
