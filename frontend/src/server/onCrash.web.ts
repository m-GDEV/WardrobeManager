/** Runs for every error that no other code handles. */
export function onCrash(action: (error: unknown) => void) {
  window.addEventListener('error', (event) => action(event.error ?? event.message));
  window.addEventListener('unhandledrejection', (event) => action(event.reason));
}
