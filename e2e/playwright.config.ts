import { defineConfig, devices } from '@playwright/test';

// One server with one account, so the tests run one after the other, in the order of their file names.
export default defineConfig({
  testDir: 'tests',
  workers: 1,
  forbidOnly: !!process.env.CI,
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    ...devices['Desktop Chrome'],
    baseURL: process.env.SERVER_URL,
    trace: 'retain-on-failure',
  },
});
