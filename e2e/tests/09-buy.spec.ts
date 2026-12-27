import { expect, test } from '@playwright/test';
import { logIn } from './app';

test('try something from a shop with your own clothes, and buy it', async ({ page }) => {
  await page.goto('/');
  await logIn(page);
  await page.getByRole('link', { name: 'Add', exact: true }).click();
  const chooser = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Thinking of buying' }).click();
  await (await chooser).setFiles('../backend/WardrobeManager.Api.Tests/Photos/transparent.png');
  await page.getByRole('radio', { name: 'Tops' }).click();
  await page.getByRole('radio', { name: 'T-shirt' }).click();
  await page.getByRole('button', { name: 'Try it on' }).click();
  await expect(page.getByText('You already own 1 like this (T-shirt).')).toBeVisible();
  await expect(page.getByRole('group', { name: 'Bottoms' })).toContainText('Bottoms');

  await page.getByRole('button', { name: 'Later' }).click();
  await page.getByRole('link', { name: 'Still deciding: 1 item' }).click();
  await page.getByRole('link', { name: 'A piece of clothing' }).last().click();
  await page.getByRole('button', { name: 'Bought it' }).click();
  await expect(page.getByRole('button', { name: 'Build an outfit with this' })).toBeVisible();
});
