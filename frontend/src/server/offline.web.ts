/** The website can't open without its server, so it keeps nothing. */
export const offline: typeof import('./offline').offline = {
  answer: () => undefined,
  photo: () => undefined,
  update: async () => {},
  clear: () => {},
};
