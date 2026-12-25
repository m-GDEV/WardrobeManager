import { expect, type Page } from '@playwright/test';
import { execFileSync } from 'node:child_process';

export const account = { name: 'Sam', email: 'sam@example.com', password: 'correct horse battery' };

const settings = (page: Page) => page.getByRole('link', { name: 'Settings', exact: true });
const logInButton = (page: Page) => page.getByRole('button', { name: 'Log in', exact: true });

export const field = (page: Page, label: string) => page.getByLabel(label, { exact: true });
export const expectLoggedIn = (page: Page) => expect(settings(page)).toBeVisible();

export async function logIn(page: Page) {
  await field(page, 'Email').fill(account.email);
  await field(page, 'Password').fill(account.password);
  await logInButton(page).click();
  await expectLoggedIn(page);
}

export async function logOut(page: Page) {
  await settings(page).click();
  await page.getByRole('button', { name: 'Log out', exact: true }).click();
  await expect(logInButton(page)).toBeVisible();
}

/** Restarts the server and waits until it answers again. Its data stays. */
export async function restartServer(page: Page) {
  execFileSync('docker', ['restart', process.env.CONTAINER!]);
  await waitForServer(page);
}

export const waitForServer = (page: Page) =>
  expect(async () => expect((await page.request.get('/health')).ok()).toBe(true)).toPass({ timeout: 30_000 });
