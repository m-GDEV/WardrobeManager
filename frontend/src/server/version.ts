import type { ServerVersion } from './api/types.gen';
import { apiVersion } from './api/version.gen';

export type Fit = 'fits' | 'updateAvailable' | 'appTooOld' | 'serverTooOld';

export function compareVersions(server: ServerVersion, app = apiVersion): Fit {
  if (app < server.oldestSupported) return 'appTooOld';
  if (app > server.current) return 'serverTooOld';
  return app < server.current ? 'updateAvailable' : 'fits';
}

export function isServerVersion(answer: unknown): answer is ServerVersion {
  const version = answer as Partial<ServerVersion> | null;
  return typeof version?.current === 'number' && typeof version.oldestSupported === 'number';
}
