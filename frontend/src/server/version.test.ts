import { expect, it } from 'vitest';
import { compareVersions } from './version';

it.each([
  [5, { current: 5, oldestSupported: 3 }, 'fits'],
  [4, { current: 5, oldestSupported: 3 }, 'updateAvailable'],
  [3, { current: 5, oldestSupported: 3 }, 'updateAvailable'],
  [2, { current: 5, oldestSupported: 3 }, 'appTooOld'],
  [6, { current: 5, oldestSupported: 3 }, 'serverTooOld'],
])('app %i with server %o: %s', (app, server, expected) => {
  expect(compareVersions(server, app)).toBe(expected);
});
