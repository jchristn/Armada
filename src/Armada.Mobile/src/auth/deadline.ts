/**
 * Deadlines for the local steps of a sign-in. The device's secure storage answers every call on one queue, and a read of a
 * biometric item holds that queue until its prompt is answered (forever, when the prompt is never shown), so a sign-in
 * that waits on the storage without a deadline can spin for good. Network calls have their own timeouts in the shared
 * client; these bound the rest.
 */

/** How long one local step of a sign-in (secure storage, the profile list) may take. */
export const SIGN_IN_STEP_TIMEOUT_MS = 10000;

/** How long a read of a saved password may wait for its biometric prompt before it counts as a failed check. */
export const BIOMETRIC_READ_TIMEOUT_MS = 60000;

/** The step a sign-in could not finish in time. */
export type SignInStep = 'token';

/** A step a session cannot do without did not finish in time. The sign-in failed; nothing was kept. */
export class SignInStalledError extends Error {
  readonly step: SignInStep;

  constructor(step: SignInStep) {
    super(`The sign-in did not finish: the device did not answer (${step}).`);
    this.name = 'SignInStalledError';
    this.step = step;
  }
}

/**
 * The result of `work`, or of `late` when `work` has not settled within `ms`. `late` may throw to fail the caller. `work`
 * keeps running; its later result is ignored. A rejection of `work` within the deadline is passed on.
 */
export async function settleWithin<T>(work: Promise<T>, ms: number, late: () => T): Promise<T> {
  let timer: ReturnType<typeof setTimeout> | null = null;
  const expired = Symbol('expired');
  try {
    const first = await Promise.race([
      work,
      new Promise<typeof expired>((resolve) => { timer = setTimeout(() => resolve(expired), ms); }),
    ]);
    if (first !== expired) return first as T;
    // Its later failure has nobody to tell.
    work.catch(() => undefined);
    return late();
  } finally {
    if (timer) clearTimeout(timer);
  }
}
