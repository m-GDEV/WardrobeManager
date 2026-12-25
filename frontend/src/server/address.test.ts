import { expect, it } from 'vitest';
import { findServer } from './address';

/** Answers for the addresses that exist. Everything else can't be reached. */
const network = (answers: Record<string, { body: string; url?: string; status?: number }>) => {
  const asked: string[] = [];
  const send = (async (url) => {
    asked.push(String(url));
    const answer = answers[String(url)];
    if (!answer) throw new TypeError('Network request failed');
    const response = new Response(answer.body, { status: answer.status ?? 200 });
    Object.defineProperty(response, 'url', { value: answer.url ?? String(url) });
    return response;
  }) as typeof fetch;
  return { asked, send };
};
const version = JSON.stringify({ current: 1, oldestSupported: 1 });

it('prefers https when the user types only a name', async () => {
  const { asked, send } = network({ 'https://home.example/api/version': { body: version }, 'http://home.example/api/version': { body: version } });

  expect(await findServer(' home.example/ ', send)).toEqual({ address: 'https://home.example', isEncrypted: true });
  expect(asked).toEqual(['https://home.example/api/version']);
});

it('falls back to http, and says the connection is not encrypted', async () => {
  const { send } = network({ 'http://192.0.2.1:5100/api/version': { body: version } });

  expect(await findServer('192.0.2.1:5100', send)).toEqual({ address: 'http://192.0.2.1:5100', isEncrypted: false });
});

it('never tries http when the user asked for https', async () => {
  const { asked, send } = network({ 'http://home.example/api/version': { body: version } });

  await expect(findServer('https://home.example', send)).rejects.toThrow("Can't reach");
  expect(asked).toEqual(['https://home.example/api/version']);
});

it('keeps the https address when http sends it there', async () => {
  const { send } = network({ 'http://home.example/api/version': { body: version, url: 'https://home.example/api/version' } });

  expect(await findServer('http://home.example', send)).toEqual({ address: 'https://home.example', isEncrypted: true });
});

it.each([
  ['a web page', '<html></html>', 200],
  ['other data', '{"current":"1"}', 200],
  ['nothing useful', 'null', 200],
  ['an error', version, 404],
])('refuses a server that answers with %s', async (_, body, status) => {
  const { send } = network({ 'https://other.example/api/version': { body, status } });

  await expect(findServer('other.example', send)).rejects.toThrow('no Wardrobe Manager server');
});
