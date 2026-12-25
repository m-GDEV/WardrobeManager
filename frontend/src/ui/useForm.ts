import { useState } from 'react';
import type { $ZodType } from 'zod/v4/core';
import { ServerError } from '@/server/client';
import { findProblems } from '@/server/rules';
import { useSubmit } from './form';

/**
 * Keeps the text of a form and checks it with the generated rules before sending.
 * A field shows its problem once the user leaves it or tries to send the form.
 */
export function useForm<T extends Record<string, string>>(rules: $ZodType, empty: T, send: (values: T) => Promise<void>) {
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

  return {
    busy,
    problem,
    field: (name: keyof T & string) => ({
      value: values[name],
      problem: refused[name] ?? (checked[name] ? problems[name] : undefined),
      onChangeText: (text: string) => {
        setValues((now) => ({ ...now, [name]: text }));
        setRefused((now) => ({ ...now, [name]: undefined }));
      },
      // Leaving a field empty isn't a mistake yet. The user may only be looking around.
      onBlur: () => { if (values[name]) setChecked((now) => ({ ...now, [name]: true })); },
    }),
    submit: async () => {
      setChecked(Object.fromEntries(Object.keys(values).map((name) => [name, true])) as Record<keyof T, boolean>);
      if (Object.keys(problems).length === 0) await sendNow();
    },
  };
}
