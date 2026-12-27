import { useState } from 'react';
import type { $ZodType } from 'zod/v4/core';
import { ServerError } from '@/server/client';
import { findProblems } from '@/server/rules';
import { useSubmit } from './form';

type TextIn<T> = { [K in keyof T]: T[K] extends string ? K : never }[keyof T] & string;

/**
 * Keeps the text of a form and checks it with the generated rules before sending.
 * A field shows its problem once the user leaves it or tries to send the form.
 */
export function useForm<T extends Record<string, unknown>>(rules: $ZodType, empty: T, send: (values: T) => Promise<void>) {
  const [values, setValues] = useState(empty);
  const [checked, setChecked] = useState<Partial<Record<keyof T, boolean>>>({});
  const [refused, setRefused] = useState<Partial<Record<string, string>>>({});
  const problems = findProblems(rules, values);

  const { busy, problem, submit: sendNow } = useSubmit(async () => {
    try {
      await send(values);
    } catch (error) {
      const known = error instanceof ServerError ? Object.entries(error.fields).filter(([name]) => name in values) : [];
      if (known.length === 0) throw error;
      setRefused(Object.fromEntries(known));
    }
  });

  const change = <K extends keyof T & string>(name: K, value: T[K]) => {
    setValues((now) => ({ ...now, [name]: value }));
    setRefused((now) => ({ ...now, [name]: undefined }));
  };

  return {
    busy,
    problem,
    values,
    change,
    /** For a list of choices, which can only be wrong once the server says so. */
    problemWith: (name: keyof T & string) => refused[name],
    field: (name: TextIn<T>) => ({
      value: values[name] as string,
      problem: refused[name] ?? (checked[name] ? problems[name] : undefined),
      onChangeText: (text: string) => change(name, text as T[typeof name]),
      // Leaving a field empty isn't a mistake yet. The user may only be looking around.
      onBlur: () => { if (values[name]) setChecked((now) => ({ ...now, [name]: true })); },
    }),
    submit: async () => {
      setChecked(Object.fromEntries(Object.keys(values).map((name) => [name, true])) as Record<keyof T, boolean>);
      if (Object.keys(problems).length === 0) await sendNow();
    },
  };
}
