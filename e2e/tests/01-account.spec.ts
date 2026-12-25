import { test } from '@playwright/test';
import { account, expectLoggedIn, field, logIn, logOut, restartServer, waitForServer } from './app';

test('set up the account, log in again, and stay logged in after a restart', async ({ page }) => {
  await waitForServer(page);
  await page.goto('/');
  await field(page, 'Name').fill(account.name);
  await field(page, 'Email').fill(account.email);
  await field(page, 'Password').fill(account.password);
  await page.getByRole('button', { name: 'Create account', exact: true }).click();
  // The tutorial shows once, and never again for this account.
  await page.getByRole('button', { name: 'Next', exact: true }).click();
  await page.getByRole('button', { name: 'Skip', exact: true }).click();
  await expectLoggedIn(page);

  await logOut(page);
  await logIn(page);

  await restartServer(page);
  await page.reload();
  await expectLoggedIn(page);
});
