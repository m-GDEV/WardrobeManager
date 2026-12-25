import { expect, test } from '@playwright/test';
import { logIn } from './app';

test('build an outfit, change it, and delete it', async ({ page }) => {
  await page.goto('/');
  await logIn(page);
  await page.getByRole('link', { name: 'Outfits', exact: true }).click();
  await page.getByRole('link', { name: 'Build an outfit' }).click();
  await expect(page.getByRole('group', { name: 'Tops' })).toHaveCount(1);
  await page.getByRole('button', { name: 'Add a piece' }).click();
  await page.getByRole('radio', { name: 'Outerwear' }).click();
  await expect(page.getByRole('group', { name: 'Outerwear' })).toContainText('Winter coat');
  await page.getByLabel('Name', { exact: true }).fill('Cold day');
  await page.getByRole('button', { name: 'Save outfit' }).click();
  await expect(page.getByRole('heading', { name: 'Cold day' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Winter coat' })).toBeVisible();

  await page.getByRole('button', { name: 'Edit' }).click();
  await page.getByRole('button', { name: 'Leave out: Outerwear' }).click();
  await page.getByRole('button', { name: 'Save outfit' }).click();
  await expect(page.getByRole('heading', { name: 'Cold day' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Winter coat' })).toHaveCount(0);

  await page.getByRole('button', { name: 'Delete' }).click();
  await page.getByRole('button', { name: 'Delete this outfit' }).click();
  await expect(page.getByText('No outfits yet')).toBeVisible();
});
