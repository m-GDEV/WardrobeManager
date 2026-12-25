import { expect, test } from '@playwright/test';
import { logIn } from './app';

test('shuffle an outfit for today', async ({ page }) => {
  await page.goto('/');
  await logIn(page);
  // An outfit needs a top and a bottom, and there are only tops so far.
  await expect(page.getByRole('button', { name: 'Plan an outfit' }).first()).toBeVisible();
  await expect(page.getByRole('button', { name: 'Shuffle' })).toHaveCount(0);
  await page.getByRole('link', { name: 'Closet', exact: true }).click();
  await page.getByRole('radio', { name: 'Tops' }).click();
  await page.getByRole('main').getByRole('link', { name: 'A piece of clothing' }).first().click();
  await page.getByRole('button', { name: 'Edit' }).click();
  await page.getByRole('radio', { name: 'Bottoms' }).click();
  await page.getByRole('radio', { name: 'Jeans' }).click();
  await page.getByRole('button', { name: 'Save' }).click();
  await expect(page.getByText('Jeans').first()).toBeVisible();

  await page.goto('/');
  await page.getByRole('button', { name: 'Shuffle' }).first().click();
  await expect(page.getByRole('button', { name: 'Shuffle again' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Outfit with 2 items' })).toBeVisible();
});
