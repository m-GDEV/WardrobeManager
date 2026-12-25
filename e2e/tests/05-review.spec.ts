import { expect, test } from '@playwright/test';
import { logIn } from './app';

const photos = ['sideways-with-location.jpg', 'sideways-with-location.heic', 'transparent.png'].map((name) => `../backend/WardrobeManager.Api.Tests/Photos/${name}`);

test('add several photos, skip the one that is there already, and sort them together', async ({ page }) => {
  await page.goto('/');
  await logIn(page);
  await page.getByRole('link', { name: 'Add', exact: true }).click();
  const chooser = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Choose photos', exact: true }).click();
  await (await chooser).setFiles(photos);
  // An earlier test already added the HEIC photo.
  await expect(page.getByText('2 photos added.')).toBeVisible();
  await expect(page.getByText('This photo is already in your closet.')).toBeVisible();
  await page.getByRole('button', { name: 'Skip sideways-with-location.heic' }).click();

  await page.getByRole('link', { name: 'Fill in the details' }).click();
  await page.getByRole('checkbox', { name: 'Item 1' }).click();
  await page.getByRole('checkbox', { name: 'Item 2' }).click();
  await page.getByRole('button', { name: 'Set type' }).click();
  await page.getByRole('radio', { name: 'Tops' }).click();
  await page.getByRole('radio', { name: 'T-shirt' }).click();
  await page.getByRole('button', { name: 'Set for 2 items' }).click();
  await expect(page.getByRole('checkbox', { name: /T-shirt/ })).toHaveCount(2);
});
