import { createClient } from '@hey-api/openapi-ts';
import { mkdtemp, readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import type { $ZodType } from 'zod/v4/core';
import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import { findProblems } from '../src/server/rules';

type Cases = { valid: Record<string, unknown>; changes: { field: string; value: unknown; ok: boolean }[] };
const shared = '../backend/WardrobeManager.Api.Tests/Rules';
const cases: Cases = JSON.parse(await readFile(`${shared}/cases.json`, 'utf8'));

// The app's half of the proof that both sides check the same way. RuleTests.cs sends the same cases to the server.
describe('generated rules', () => {
  let folder: string;
  let rules: $ZodType;

  beforeAll(async () => {
    folder = await mkdtemp(join(import.meta.dirname, '../node_modules/.rules-'));
    await createClient({
      input: `${shared}/example-api.json`,
      output: folder,
      plugins: [{ name: 'zod', compatibilityVersion: 'mini' }],
      logs: { level: 'silent' },
    });
    rules = (await import(/* @vite-ignore */ join(folder, 'zod.gen.ts'))).zExampleRequest;
  });
  afterAll(() => rm(folder, { recursive: true }));

  it('accept the valid example', () => {
    expect(findProblems(rules, cases.valid)).toEqual({});
  });

  it.each(cases.changes)('$field = $value: $ok', ({ field, value, ok }) => {
    const problems = findProblems(rules, { ...cases.valid, [field]: value });

    expect(Object.keys(problems)).toEqual(ok ? [] : [field]);
  });
});
