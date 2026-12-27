import { expect, test } from '@playwright/test';
import { logIn } from './app';

test('plan what to wear today, and take it back', async ({ page }) => {
  await page.goto('/');
  await logIn(page);
  await page.getByRole('button', { name: 'Plan an outfit' }).first().click();
  await page.getByRole('button', { name: 'Build something new' }).click();
  await page.getByRole('button', { name: 'Wear this' }).click();
  await expect(page.getByRole('heading', { name: 'Tomorrow' })).toBeVisible();
  await page.getByRole('link', { name: /^Outfit with/ }).click();

  await page.getByRole('button', { name: 'Skip it' }).click();
  await expect(page.getByText("This doesn't count as worn.")).toBeVisible();
  await page.goto('/week');
  await page.getByRole('group', { name: 'Today' }).getByRole('link', { name: /Skipped/ }).click();
  await page.getByRole('button', { name: 'Remove from this day' }).click();
  await expect(page.getByRole('group', { name: 'Today' }).getByRole('link')).toHaveCount(0);
});
