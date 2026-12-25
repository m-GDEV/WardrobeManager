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

it('sends the same problem once, and never more than 20', async () => {
  const reports = open();
  reports.start();
  for (let i = 0; i < 50; i++) { reports.add(new Error('Again')); reports.add(new Error(`Problem ${i}`)); }
  await settle();
  expect(sent).toHaveLength(20);
  expect(sent.filter((message) => message === 'Again')).toHaveLength(1);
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
