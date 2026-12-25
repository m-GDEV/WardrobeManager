import { expect, it } from 'vitest';
import { zSetUpRequest } from './api/zod.gen';
import { findProblems } from './rules';

const valid = { name: 'Sam', email: 'sam@example.com', password: 'long enough' };

it.each([
  ['name', '', 'Fill this in.'],
  ['name', '  ', 'Fill this in.'],
  ['name', 'a'.repeat(101), 'Use at most 100 characters.'],
  ['email', '', 'Fill this in.'],
  ['email', 'sam', 'Enter a valid email address.'],
  ['password', '', 'Fill this in.'],
  ['password', 'short', 'Use at least 8 characters.'],
])('%s = "%s" says: %s', (field, value, message) => {
  expect(findProblems(zSetUpRequest, { ...valid, [field]: value })).toEqual({ [field]: message });
});
