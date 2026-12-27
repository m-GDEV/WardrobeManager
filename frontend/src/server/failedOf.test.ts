import { expect, it, vi } from 'vitest';
vi.mock('expo-router', () => ({ useFocusEffect: vi.fn() }));
vi.mock('./session', () => ({}));
vi.mock('./offline', () => ({ offline: {} }));
const { failedOf } = await import('./useLoad');

const load = (data: unknown, problem = '') => ({ data, problem, load: vi.fn(async () => {}) });

it('says what went wrong when any part is missing', () => {
  expect(failedOf(load([]), load(undefined, 'No connection')).failed).toBe('No connection');
});

it('says nothing while loading, or when old data is still there', () => {
  expect(failedOf(load([]), load(undefined)).failed).toBe('');
  expect(failedOf(load([], 'No connection'), load([])).failed).toBe('');
});

it('only loads again what failed', () => {
  const [good, bad] = [load([]), load(undefined, 'No connection')];
  failedOf(good, bad).retry();
  expect(good.load).not.toHaveBeenCalled();
  expect(bad.load).toHaveBeenCalledOnce();
});
