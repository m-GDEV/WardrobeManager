import { expect, test } from '@playwright/test';
import { execFileSync } from 'node:child_process';
import { account, expectLoggedIn, field, logIn } from './app';

test('reset a forgotten password, then choose a new one in Settings', async ({ page, browser }) => {
  await page.goto('/');
  await logIn(page);

  const output = execFileSync('docker', ['exec', process.env.CONTAINER!, 'reset-password'], { encoding: 'utf8' });
  const password = /New password: (\S+)/.exec(output)![1]!;
  await page.reload();
  await field(page, 'Email').fill(account.email);
  await field(page, 'Password').fill(password);
  await page.getByRole('button', { name: 'Log in', exact: true }).click();
  await expectLoggedIn(page);

  await page.getByRole('link', { name: 'Settings', exact: true }).click();
  await page.getByRole('button', { name: 'Change password', exact: true }).click();
  await field(page, 'Current password').fill(password);
  await field(page, 'New password').fill(account.password);
  await page.getByRole('button', { name: 'Save password', exact: true }).click();
  await expect(page.getByText('Your password is changed.')).toBeVisible();

  const other = await browser.newPage();
  await other.goto('/');
  await logIn(other);
});
