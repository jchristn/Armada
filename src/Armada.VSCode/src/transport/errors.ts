/*
 * User-facing explanations for the errors the shared client throws (ApiError with the HTTP status and the server's
 * data.code, NetworkError, TimeoutError, RequestCancelledError) and for the host's own NotConnectedError.
 */

import { ApiError, apiErrorCode, ELEVATION_REQUIRED_CODE, NetworkError, PERSON_ONLY_CODE, RequestCancelledError, TimeoutError } from 'armada-ai-client';
import { runtimeLoginErrorText } from '@dashboard/lib/runtimeLogins';
import { t, tf } from '../i18n';

/** Thrown by a command that needs a connection when there is none. */
export class NotConnectedError extends Error {
  public constructor(message = t('Armada is not connected.')) {
    super(message);
    this.name = 'NotConnectedError';
  }
}

/** True when the fix is to connect (again): no connection, or the Admiral rejected the credential. */
export function needsConnection(err: unknown): boolean {
  return err instanceof NotConnectedError || (err instanceof ApiError && err.status === 401);
}

/** True when the error is an ApiError with the status. */
export function hasStatus(err: unknown, status: number): boolean {
  return err instanceof ApiError && err.status === status;
}

/** The server's message for an ApiError, or null. */
export function serverMessage(err: unknown): string | null {
  return err instanceof ApiError && err.message && !/^\d{3}: /.test(err.message) ? err.message : null;
}

/** A user-facing explanation for any error. Never throws. */
export function describeError(err: unknown): string {
  if (err instanceof NotConnectedError) return t('Armada is not connected. Run "Armada: Connect", or start the local Admiral.');
  if (err instanceof TimeoutError) return t('The Armada server did not respond in time. Try again, or check the Admiral.');
  if (err instanceof RequestCancelledError) return t('The request was cancelled.');
  if (err instanceof NetworkError) return tf('Cannot reach the Armada server: {{reason}}. Check that the Admiral is running, or pick another with "Armada: Connect".', { reason: networkMessage(err) });
  if (err instanceof ApiError) {
    const code = apiErrorCode(err);
    const message = serverMessage(err);
    const detail = message ? ` (${message})` : '';
    // A runtime login error says what to do next (move the captains, drain the login, reconnect its Harbor).
    const loginAdvice = code ? runtimeLoginErrorText(code) : null;
    if (loginAdvice && (code !== 'DuplicateEntity' || /login/i.test(message ?? ''))) return t(loginAdvice);
    switch (err.status) {
      case 401:
        return t('Armada rejected the credential (401). Run "Armada: Connect" and sign in again.');
      case 403:
        // The extension's own words for these two say what to do (connection/passwordPrompt.ts).
        if (message && (code === PERSON_ONLY_CODE || code === ELEVATION_REQUIRED_CODE)) return message;
        return tf('Your Armada credential is not allowed to do this (403){{detail}}.', { detail });
      case 404:
        return code === 'BlackBoxNotFound'
          ? tf('No black box entry was found (404){{detail}}. The mission may not have failed, or the entry expired.', { detail })
          : tf('Not found (404){{detail}}. The id may be wrong, or this Armada server does not have the route yet.', { detail });
      case 409:
        return tf('The request conflicts with the current state (409){{detail}}.', { detail });
      case 410:
        return tf('A black box object is missing from storage (410 {{code}}){{detail}}.', { code: code ?? 'BlackBoxObjectMissing', detail });
      case 400:
      case 422:
        return tf('Armada rejected the request ({{status}}){{detail}}.', { status: err.status, detail });
      case 501:
        return tf('This Armada server does not support that operation (501 {{code}}){{detail}}. Upgrade the Admiral.', { code: code ?? 'NotImplemented', detail });
      case 503:
        if (code === 'BlackBoxActionsUnavailable') return tf('This Armada server cannot run black box recovery actions (503 BlackBoxActionsUnavailable){{detail}}. Follow the steps by hand.', { detail });
        if (code === 'BlackBoxStoreUnavailable') return tf('The black box store is unavailable (503 BlackBoxStoreUnavailable){{detail}}. Try again later.', { detail });
        return tf('The Armada server is unavailable (503 {{code}}){{detail}}. Try again later.', { code: code ?? 'Unavailable', detail });
      default:
        return tf('Armada server error ({{status}}){{detail}}.', { status: err.status, detail });
    }
  }
  if (err instanceof Error) return err.message;
  return String(err);
}

function networkMessage(err: NetworkError): string {
  const cause = err.cause;
  if (cause instanceof Error) {
    const inner = (cause as { cause?: unknown }).cause;
    if (inner instanceof Error && inner.message) return `${cause.message} (${inner.message})`;
    if (cause.message && cause.message !== err.message) return `${err.message} (${cause.message})`;
  }
  return err.message;
}
