import type { ReactElement } from 'react';
import { render } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { vi } from 'vitest';
import type { PortalConfig, SessionInfo } from '../api/types';
import { StaticSessionProvider, type SessionState } from '../context/SessionContext';
import { ThemeProvider } from '../context/ThemeContext';

export interface MockResponse {
  status?: number;
  body?: unknown;
}

export interface RecordedCall {
  method: string;
  path: string;
  headers: Record<string, string>;
  body: unknown;
  credentials: RequestCredentials | undefined;
}

type Handler = MockResponse | ((call: RecordedCall) => MockResponse);

/**
 * Replaces global fetch. Keys are "METHOD /path" (path after /api/v1, query string included or not). Unmatched
 * calls return 404. Returns the list of calls made.
 */
export function mockFetch(routes: Record<string, Handler>): RecordedCall[] {
  const calls: RecordedCall[] = [];
  const fn = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = typeof input === 'string' ? input : input.toString();
    const path = url.replace(/^\/api\/v1/, '');
    const method = (init?.method ?? 'GET').toUpperCase();
    const call: RecordedCall = {
      method,
      path,
      headers: (init?.headers ?? {}) as Record<string, string>,
      body: init?.body ? JSON.parse(String(init.body)) : undefined,
      credentials: init?.credentials,
    };
    calls.push(call);
    const handler = routes[`${method} ${path}`] ?? routes[`${method} ${path.split('?')[0]}`];
    const result = typeof handler === 'function' ? handler(call) : handler ?? { status: 404, body: { Error: 'NotFound', Message: 'Not found.' } };
    const status = result.status ?? 200;
    const text = result.body === undefined ? '' : JSON.stringify(result.body);
    return new Response(status === 204 ? null : text, { status, headers: { 'Content-Type': 'application/json' } });
  });
  vi.stubGlobal('fetch', fn);
  return calls;
}

export const baseConfig: PortalConfig = {
  SignupMode: 'CodeRequired',
  BillingEnabled: true,
  PaymentPublishableKey: 'pk_test_123',
  AppStoreUrl: 'https://apps.apple.com/app/armada',
  PlayStoreUrl: 'https://play.google.com/store/apps/details?id=armada',
  SupportEmail: 'support@example.com',
  DefaultAdmiralUrl: 'https://admiral.example.com',
  ReleasesUrl: 'https://github.com/jchristn/Armada/releases',
  DeletionGraceDays: 14,
};

export const userSession: SessionInfo = {
  SignedIn: true,
  IsStaff: false,
  CsrfToken: 'csrf-1',
  Email: 'ada@acme.example',
  FirstName: 'Ada',
  LastName: 'Lovelace',
  UserId: 'usr_1',
  TenantId: 'ten_1',
  TenantName: 'Acme',
  IsTenantAdmin: true,
  AccountId: 'acc_1',
  AccountState: 'Active',
  AdmiralUrl: 'https://admiral.example.com',
  PlanName: 'Free',
  SubscriptionStatus: 'Active',
  Restricted: false,
};

export const signedOut: SessionInfo = { SignedIn: false, IsStaff: false, CsrfToken: 'csrf-0' };

interface RenderOptions {
  route?: string;
  path?: string;
  session?: Partial<SessionState>;
}

/** Renders a page inside a router and a fixed session. */
export function renderPage(ui: ReactElement, { route = '/', path = '*', session = {} }: RenderOptions = {}) {
  return render(
    <ThemeProvider>
      <StaticSessionProvider value={{ config: baseConfig, session: signedOut, ...session }}>
        <MemoryRouter initialEntries={[route]}>
          <Routes>
            <Route path={path} element={ui} />
            <Route path="*" element={<div data-testid="elsewhere" />} />
          </Routes>
        </MemoryRouter>
      </StaticSessionProvider>
    </ThemeProvider>,
  );
}
