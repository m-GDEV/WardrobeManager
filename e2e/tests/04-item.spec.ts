import { expect, test } from '@playwright/test';
import { logIn } from './app';

test('fill in an item, delete it, and restore it', async ({ page }) => {
  await page.goto('/closet');
  await logIn(page);
  await page.goto('/closet');
  await page.getByRole('link', { name: 'A piece of clothing' }).first().click();

  await page.getByRole('button', { name: 'Edit' }).click();
  await page.getByRole('radio', { name: 'Outerwear' }).click();
  await page.getByRole('radio', { name: 'Coat' }).click();
  await page.getByRole('checkbox', { name: 'Navy' }).click();
  await page.getByLabel('Name', { exact: true }).fill('Winter coat');
  await page.getByRole('button', { name: 'Save' }).click();
  await expect(page.getByRole('heading', { name: 'Winter coat' })).toBeVisible();
  await expect(page.getByText('Navy')).toBeVisible();

  await page.getByRole('button', { name: 'Delete' }).click();
  await expect(page.getByRole('heading', { name: 'Closet' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Winter coat' })).toHaveCount(0);

  await page.goto('/deleted');
  await page.getByRole('link', { name: 'Winter coat' }).click();
  await page.getByRole('button', { name: 'Restore' }).click();
  await expect(page.getByRole('button', { name: 'Edit' })).toBeVisible();
  await page.goto('/closet');
  await expect(page.getByRole('link', { name: 'Winter coat' })).toBeVisible();
});
