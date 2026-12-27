type Handler = (error: unknown, isFatal?: boolean) => void;
declare const ErrorUtils: { getGlobalHandler: () => Handler; setGlobalHandler: (handler: Handler) => void };

/** Runs for every error that no other code handles. */
export function onCrash(action: (error: unknown) => void) {
  const before = ErrorUtils.getGlobalHandler();
  ErrorUtils.setGlobalHandler((error, isFatal) => {
    action(error);
    before(error, isFatal);
  });
}
