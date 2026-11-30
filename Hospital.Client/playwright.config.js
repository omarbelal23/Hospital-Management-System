import { defineConfig } from '@playwright/test';

const connectionString = process.env.MEDICORE_DEMO_CONNECTION;
const requiredPassword = process.env.MEDICORE_E2E_PASSWORD;
if (!connectionString || !requiredPassword) throw new Error('Use work/run-e2e.ps1 to prepare the isolated MediCore demo database and test password.');

export default defineConfig({
  testDir: './tests/e2e',
  fullyParallel: false,
  workers: 1,
  timeout: 45_000,
  expect: { timeout: 10_000 },
  reporter: 'list',
  use: { baseURL: 'http://127.0.0.1:5173', browserName: 'chromium', headless: true, trace: 'retain-on-failure' },
  webServer: [
    {
      command: 'dotnet run --project ../Hospital.API --configuration Release --no-build',
      url: 'http://127.0.0.1:5136/health',
      reuseExistingServer: false,
      timeout: 120_000,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development', ASPNETCORE_URLS: 'http://127.0.0.1:5136',
        ConnectionStrings__DefaultConnection: connectionString,
        Jwt__Key: 'MediCore.Local.Playwright.Only.Signing.Key.2026.Demo.Test.Only',
        Jwt__Issuer: 'MediCoreLocalE2E', Jwt__Audience: 'MediCoreLocalE2EClient', Jwt__DurationInMinutes: '15',
        AllowedHosts: 'localhost;127.0.0.1', Cors__AllowedOrigins__0: 'http://127.0.0.1:5173',
        Email__DevelopmentMode: 'Console',
      },
    },
    {
      command: 'npm run dev -- --host 127.0.0.1 --port 5173 --strictPort',
      url: 'http://127.0.0.1:5173',
      reuseExistingServer: false,
      timeout: 60_000,
      env: { VITE_API_PROXY_TARGET: 'http://127.0.0.1:5136' },
    },
  ],
});
