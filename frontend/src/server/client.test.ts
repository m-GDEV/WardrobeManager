import { beforeEach, describe, expect, it } from 'vitest';
import { apiVersion } from './api/version.gen';
import { createClient, NoConnection, ServerError } from './client';

const json = (status: number, body: object = {}) => new Response(JSON.stringify(body), { status });

describe('the phone login', () => {
  let time: number;
  let saved: Map<string, string>;
  let calls: string[];
  let refresh: () => Response | Promise<Response>;
  let validToken: string;
  let versions: Set<string | undefined>;

  const client = () => {
    let count = 0;
    const tokens = () => {
      validToken = `access-${++count}`;
      return json(200, { accessToken: validToken, refreshToken: `refresh-${count}`, expiresIn: 900 });
    };
    refresh = tokens;
    return createClient({
      store: { get: (k) => saved.get(k) ?? null, set: (k, v) => { saved.set(k, v); }, remove: (k) => { saved.delete(k); } },
      address: () => 'http://server',
      useCookie: false,
      now: () => time,
      fetch: async (url, init) => {
        const path = String(url).replace('http://server/api', '');
        calls.push(path);
        versions.add((init!.headers as Record<string, string>)['Api-Version']);
        if (path === '/login') return tokens();
        if (path === '/refresh') return refresh();
        if (path === '/me/password') return tokens();
        const sent = (init!.headers as Record<string, string>).Authorization;
        return sent === `Bearer ${validToken}` ? json(200, { name: 'Sam' }) : json(401);
      },
    });
  };

  beforeEach(() => {
    time = 0;
    saved = new Map();
    calls = [];
    versions = new Set();
  });

  it('renews by itself when the token has run out', async () => {
    const server = client();
    await server.logIn('sam@example.com', 'password');
    time += 16 * 60 * 1000;

    expect(await server.get('/api/me')).toEqual({ name: 'Sam' });
    expect(calls).toEqual(['/login', '/refresh', '/me']);
    expect(saved.get('refreshToken')).toBe('refresh-2');
  });

  it('renews and tries again when the server refuses a token early', async () => {
    const server = client();
    await server.logIn('sam@example.com', 'password');
    validToken = 'something else';

    expect(await server.get('/api/me')).toEqual({ name: 'Sam' });
    expect(calls).toEqual(['/login', '/me', '/refresh', '/me']);
  });

  it('sends its version with every request', async () => {
    const server = client();
    await server.logIn('sam@example.com', 'password');
    time += 16 * 60 * 1000;
    await server.get('/api/me');

    expect(versions).toEqual(new Set([String(apiVersion)]));
  });

  it('passes on which field the server refused', async () => {
    const server = createClient({
      store: { get: () => null, set: () => {}, remove: () => {} },
      address: () => '',
      useCookie: true,
      fetch: async () => json(400, { errors: { Name: ['Too long.'] } }),
    });

    await expect(server.setUp({ name: '', email: '', password: '' })).rejects.toMatchObject({ message: 'Too long.', fields: { name: 'Too long.' } });
  });

  it('renews once for many requests at the same time', async () => {
    saved.set('refreshToken', 'from last time');

    const server = client();
    await Promise.all([server.get('/api/me'), server.get('/api/me'), server.get('/api/me')]);

    expect(calls.filter((path) => path === '/refresh')).toHaveLength(1);
  });

  it('ends when the server refuses to renew it', async () => {
    saved.set('refreshToken', 'too old');
    const server = client();
    refresh = () => json(401);

    await expect(server.get('/api/me')).rejects.toBeInstanceOf(ServerError);
    expect(server.mayBeLoggedIn()).toBe(false);
  });

  it('keeps the new login after changing the password, also when a renewal was still on its way', async () => {
    const server = client();
    await server.logIn('sam@example.com', 'password');
    let refuse = () => {};
    refresh = () => new Promise((resolve) => { refuse = () => resolve(json(401)); });
    validToken = 'something else';
    const request = server.get('/api/me');
    await new Promise((done) => setTimeout(done));

    await server.changePassword({ currentPassword: 'password', newPassword: 'a new password' });
    refuse();

    expect(await request).toEqual({ name: 'Sam' });
    expect(saved.get('refreshToken')).toBe('refresh-2');
  });

  it.each([
    ['is down', () => Promise.reject(new TypeError('Network request failed')), NoConnection],
    ['is restarting', () => json(502), ServerError],
    ['has another version', () => json(426), ServerError],
  ])('survives when the server %s', async (_, answer, error) => {
    saved.set('refreshToken', 'still good');
    const server = client();
    refresh = answer;

    await expect(server.get('/api/me')).rejects.toBeInstanceOf(error);
    expect(server.mayBeLoggedIn()).toBe(true);
  });
});
