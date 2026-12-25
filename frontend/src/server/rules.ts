import type { $ZodIssue, $ZodType } from 'zod/v4/core';
import { safeParse } from 'zod/mini';

const NOT_BLANK = String(/\S/);
const EMAIL = String(/^[^@\r\n]+@[^@\r\n]+$/);

function describe(issue: $ZodIssue, value: unknown): string {
  if (value === undefined || value === null || (typeof value === 'string' && !value.trim())) return 'Fill this in.';
  const count = (n: number | bigint, unit: string) => `${n} ${unit}${Number(n) === 1 ? '' : 's'}`;
  switch (issue.code) {
    case 'too_small':
      if (issue.origin === 'string') return `Use at least ${count(issue.minimum, 'character')}.`;
      if (issue.origin === 'array') return `Choose at least ${issue.minimum}.`;
      return `Use ${issue.minimum} or more.`;
    case 'too_big':
      if (issue.origin === 'string') return `Use at most ${count(issue.maximum, 'character')}.`;
      if (issue.origin === 'array') return `Choose at most ${issue.maximum}.`;
      return `Use ${issue.maximum} or less.`;
    case 'invalid_format':
      if (issue.pattern === NOT_BLANK) return 'Fill this in.';
      if (issue.pattern === EMAIL) return 'Enter a valid email address.';
      return "This doesn't look right.";
    default:
      return "This doesn't look right.";
  }
}

/** Checks input with the rules generated from the server. Returns one message for each field that has a problem. */
export function findProblems<T extends object>(rules: $ZodType, values: T): Partial<Record<keyof T, string>> {
  const problems: Partial<Record<keyof T, string>> = {};
  for (const issue of safeParse(rules, values).error?.issues ?? []) {
    const field = issue.path[0] as keyof T;
    problems[field] ??= describe(issue, values[field]);
  }
  return problems;
}
