import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  ApiError, createCredential, getCsrfToken, getSession, listUsers, login, setCsrfToken, setUnauthorizedHandler,
  TenantChoiceRequiredError, updateProfile,
} from './client';
import { mockFetch, userSession } from '../test/utils';

describe('api client', () => {
  beforeEach(() => {
    setCsrfToken('');
    setUnauthorizedHandler(null);
  });
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('keeps the CSRF token from GET /session and sends it on state-changing requests only', async () => {
    const calls = mockFetch({
      'GET /session': { body: { ...userSession, CsrfToken: 'tok-abc' } },
      'GET /users': { body: [] },
      'POST /credentials': { body: { Id: 'crd_1', Name: 'x', BearerToken: 'secret' } },
    });

    await getSession();
    expect(getCsrfToken()).toBe('tok-abc');
    await listUsers();
    await createCredential('x');

    const get = calls.find((c) => c.path === '/users')!;
    const post = calls.find((c) => c.path === '/credentials')!;
    expect(get.headers['X-CSRF-Token']).toBeUndefined();
    expect(post.headers['X-CSRF-Token']).toBe('tok-abc');
    expect(post.body).toEqual({ Name: 'x' });
    expect(calls.every((c) => c.credentials === 'same-origin')).toBe(true);
  });

  it('sends the token on PUT and picks up a rotated token from a SessionInfo response', async () => {
    setCsrfToken('first');
    const calls = mockFetch({ 'PUT /account/profile': { body: { ...userSession, CsrfToken: 'second' } } });
    await updateProfile('Ada', 'L');
    expect(calls[0].headers['X-CSRF-Token']).toBe('first');
    expect(getCsrfToken()).toBe('second');
  });

  it('turns an ApiErrorResponse into an ApiError with the server message', async () => {
    mockFetch({ 'GET /users': { status: 409, body: { Error: 'Conflict', Message: 'The user limit (3) is reached.' } } });
    const err = await listUsers().catch((e) => e);
    expect(err).toBeInstanceOf(ApiError);
    expect(err.status).toBe(409);
    expect(err.error).toBe('Conflict');
    expect(err.message).toBe('The user limit (3) is reached.');
  });

  it('falls back to a plain message when the error body is empty', async () => {
    mockFetch({ 'GET /users': { status: 500 } });
    const err = await listUsers().catch((e) => e);
    expect(err.message).toBe('The service had a problem. Try again later.');
  });

  it('calls the unauthorized handler on a 401 from a signed-in request', async () => {
    const handler = vi.fn();
    setUnauthorizedHandler(handler);
    mockFetch({ 'GET /users': { status: 401, body: { Error: 'Unauthorized', Message: 'Sign in.' } } });
    await expect(listUsers()).rejects.toBeInstanceOf(ApiError);
    expect(handler).toHaveBeenCalledTimes(1);
  });

  it('does not redirect on a 401 from the sign-in request', async () => {
    const handler = vi.fn();
    setUnauthorizedHandler(handler);
    mockFetch({ 'POST /session/login': { status: 401, body: { Error: 'Unauthorized', Message: 'The email or password is wrong.' } } });
    const err = await login('a@b.c', 'pw').catch((e) => e);
    expect(err.message).toBe('The email or password is wrong.');
    expect(handler).not.toHaveBeenCalled();
  });

  it('reports a 409 with tenants as TenantChoiceRequiredError', async () => {
    mockFetch({ 'POST /session/login': { status: 409, body: { Tenants: [{ Id: 'ten_a', Name: 'A' }, { Id: 'ten_b', Name: 'B' }] } } });
    const err = await login('a@b.c', 'pw').catch((e) => e);
    expect(err).toBeInstanceOf(TenantChoiceRequiredError);
    expect(err.tenants.map((t: { Id: string }) => t.Id)).toEqual(['ten_a', 'ten_b']);
  });
});
