import { CanDeactivateFn } from '@angular/router';

/** A page that may hold typed text it does not want to lose without asking. */
export interface CanLeaveForm {
  /** True to leave at once; a promise that resolves true once the person agreed. */
  canLeave(): boolean | Promise<boolean>;
}

/**
 * Router-level guard: covers in-app links, the browser's own back and forward, and the hardware back
 * button on a phone, because all of them end up as a router navigation. A full page unload is caught
 * by the page itself with beforeunload.
 */
export const unsavedChangesGuard: CanDeactivateFn<CanLeaveForm> = (component) => {
  if (!component?.canLeave) {
    return true;
  }

  return component.canLeave();
};
