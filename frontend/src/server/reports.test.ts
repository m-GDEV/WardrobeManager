import { beforeEach, expect, it } from 'vitest';
import type { ReportProblemRequest } from './api/types.gen';
import { NoConnection, ServerError } from './client';
import { createReports } from './reports';

let kept: Map<string, string>;
let sent: string[];
let answer: () => Promise<void>;
const open = () => createReports(
  { get: (key) => kept.get(key) ?? null, set: (key, value) => { kept.set(key, value); }, remove: (key) => { kept.delete(key); } },
  async ({ message }: ReportProblemRequest) => { await answer(); sent.push(message); },
);
const settle = () => new Promise((done) => { setTimeout(done); });

beforeEach(() => { [kept, sent, answer] = [new Map(), [], async () => {}]; });

it('waits for the login, also when the app closes first', async () => {
  open().add(new Error('Broken'));
  await settle();
  expect(sent).toEqual([]);

  open().start();
  await settle();
  expect(sent).toEqual(['Broken']);
  expect(kept.size).toBe(0);
});

it('keeps a report until there is a connection', async () => {
  answer = async () => { throw new NoConnection(); };
  const reports = open();
  reports.start();
  reports.add(new Error('Broken'));
  await settle();
  expect(kept.size).toBe(1);

  answer = async () => {};
  reports.start();
  await settle();
  expect(sent).toEqual(['Broken']);
});

it('drops a report that the server refuses, and goes on', async () => {
  let isFirst = true;
  answer = async () => { if (isFirst) { isFirst = false; throw new ServerError(400, 'No'); } };
  const reports = open();
  reports.add(new Error('A'));
  reports.add(new Error('B'));
  reports.start();
  await settle();
  expect(sent).toEqual(['B']);
  expect(kept.size).toBe(0);
});

it('sends every occurrence, but one error only once', async () => {
  const reports = open();
  reports.start();
  const error = new Error('Again');
  for (const each of [error, error, new Error('Again'), new Error('Again')]) reports.add(each);
  await settle();
  expect(sent).toEqual(['Again', 'Again', 'Again']);
});

it('keeps the newest 100 while there is no connection', async () => {
  const reports = open();
  for (let i = 1; i <= 120; i++) reports.add(new Error(`Problem ${i}`));
  reports.start();
  await settle();
  expect([sent.length, sent[0], sent.at(-1)]).toEqual([100, 'Problem 21', 'Problem 120']);
});

it('leaves out what is not a mistake in the app', async () => {
  const reports = open();
  reports.start();
  reports.add(new NoConnection());
  reports.add(new ServerError(500, 'Server'));
  reports.add('Text ');
  reports.add(new Error('a'.repeat(9000)));
  await settle();
  expect(sent).toEqual(['Text', 'a'.repeat(500)]);
});
