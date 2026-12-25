import { isServerVersion } from './version';

const PATH = '/api/version';
const TIMEOUT = 8_000;

/**
 * Finds the server behind what the user typed. Without http or https in front, it tries https first.
 * Nothing private is sent, so this is safe to do before warning about an unencrypted connection.
 */
export async function findServer(typed: string, send: typeof fetch = fetch): Promise<{ address: string; isEncrypted: boolean }> {
  const trimmed = typed.trim().replace(/\/+$/, '');
  const options = /^https?:\/\//i.test(trimmed) ? [trimmed] : [`https://${trimmed}`, `http://${trimmed}`];
  let answered = false;

  for (const option of options) {
    const stop = new AbortController();
    const timer = setTimeout(() => stop.abort(), TIMEOUT);
    try {
      const response = await send(option + PATH, { signal: stop.signal, credentials: 'omit' });
      answered = true;
      if (!response.ok || !isServerVersion(await response.json())) continue;

      // Many servers send http on to https. Keep the address it ended up at.
      const address = response.url.endsWith(PATH) ? response.url.slice(0, -PATH.length) : option;
      return { address, isEncrypted: /^https:/i.test(address) };
    } catch {
      // Try the next one.
    } finally {
      clearTimeout(timer);
    }
  }

  throw new Error(answered
    ? "There is no Wardrobe Manager server at this address. Check it for typing mistakes."
    : "Can't reach a server at this address. Check it for typing mistakes, and check your connection.");
}
