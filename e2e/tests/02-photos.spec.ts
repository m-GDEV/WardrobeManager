import { expect, test } from '@playwright/test';
import { logIn } from './app';

const photo = '../backend/WardrobeManager.Api.Tests/Photos/sideways-with-location.heic';

test('add a photo and see it in the closet', async ({ page }) => {
  await page.goto('/');
  await logIn(page);

  await page.getByRole('link', { name: 'Add', exact: true }).click();
  const chooser = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Choose photos', exact: true }).click();
  await (await chooser).setFiles(photo);
  await expect(page.getByText('1 photo added.')).toBeVisible();

  await page.getByRole('link', { name: 'Closet', exact: true }).click();
  const image = page.getByRole('img', { name: 'A piece of clothing' });
  await expect(image).toBeVisible();
  // A broken image is visible too, but has no size of its own.
  await expect.poll(() => image.evaluate((element: HTMLImageElement) => element.naturalWidth)).toBeGreaterThan(0);
});
