import { readFileSync } from 'node:fs';
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { LegacyPageRedirect, PersonaRedirect, PlanningRedirect } from './LegacyNavRedirects';
import { getEmployeeByName } from 'armada-ai-client';
import { translateTemplate } from '../i18n/runtime';
import { blackBoxHref, cliPermissionsHref } from '../lib/navTargets';

const { ApiError } = vi.hoisted(() => ({
  ApiError: class extends Error { constructor(message: string, public status: number) { super(message); } },
}));
vi.mock('armada-ai-client', () => ({ ApiError, getEmployeeByName: vi.fn() }));

const localeValue = { t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params) };
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));

function Probe() {
  const location = useLocation();
  return (
    <>
      <div data-testid="location">{location.pathname + location.search + location.hash}</div>
      <div data-testid="state">{JSON.stringify(location.state ?? null)}</div>
    </>
  );
}

function renderAt(entry: Entry) {
  cleanup();
  renderPage(entry);
  return screen.getByTestId('location').textContent;
}

type Entry = string | { pathname: string; search?: string; hash?: string; state?: unknown };

function renderPage(entry: Entry) {
  render(
    <MemoryRouter initialEntries={[entry]}>
      <Routes>
        <Route path="/planning" element={<PlanningRedirect />} />
        <Route path="/planning/:id" element={<PlanningRedirect />} />
        <Route path="/events" element={<LegacyPageRedirect to="/activity?source=events" />} />
        <Route path="/signals" element={<LegacyPageRedirect to="/activity?source=events" />} />
        <Route path="/signals/:id" element={<LegacyPageRedirect to="/activity?source=events" />} />
        <Route path="/activity" element={<Probe />} />
        <Route path="/dispatch" element={<Probe />} />
        <Route path="/executives" element={<Probe />} />
        <Route path="/conversations/:id" element={<Probe />} />
        <Route path="/vessels/:id" element={<Probe />} />
        <Route path="/organization" element={<Probe />} />
        <Route path="/employees/:id" element={<Probe />} />
        <Route path="/personas" element={<LegacyPageRedirect to="/organization?tab=employees" />} />
        <Route path="/personas/:name" element={<PersonaRedirect />} />
      </Routes>
    </MemoryRouter>,
  );
}

describe('redirects kept in 2.x', () => {
  it('/planning lands on the executives and keeps the router state', () => {
    expect(renderAt({ pathname: '/planning', state: { draft: 'Plan it' } })).toBe('/executives');
    expect(screen.getByTestId('state').textContent).toBe(JSON.stringify({ draft: 'Plan it' }));
  });

  it('/planning/:id opens the conversation the session became, keeping other query parameters', () => {
    expect(renderAt('/planning/psn_42')).toBe('/conversations/psn_42');
    expect(renderAt('/planning/psn_7?from=workspace')).toBe('/conversations/psn_7?from=workspace');
  });

  it('/signals and /signals/:id land on the event log', () => {
    expect(renderAt('/signals')).toBe('/activity?source=events');
    expect(renderAt('/signals/sig_1')).toBe('/activity?source=events');
  });

  it('/planning that names a vessel lands on the conversations on that vessel', () => {
    expect(renderAt('/planning?vesselId=vsl_9')).toBe('/vessels/vsl_9#conversations');
    expect(renderAt('/planning?vessel=vsl_9&from=push')).toBe('/vessels/vsl_9?from=push#conversations');
  });

  it('/personas lands on the employee list', () => {
    expect(renderAt('/personas')).toBe('/organization?tab=employees');
  });

  it('/personas/:name lands on the page of the employee with that name', async () => {
    vi.mocked(getEmployeeByName).mockResolvedValue({ id: 'emp_1' } as never);
    cleanup();
    renderPage('/personas/Test%20Engineer');
    expect(await screen.findByTestId('location')).toHaveTextContent('/employees/emp_1');
    expect(getEmployeeByName).toHaveBeenCalledWith('Test Engineer');
  });

  it('/personas/:name says so when no employee has the name, and offers a retry when the lookup failed', async () => {
    vi.mocked(getEmployeeByName).mockRejectedValue(new ApiError('gone', 404));
    renderPage('/personas/Nobody');
    expect(await screen.findByText(/no employee is called Nobody/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Open Employees' })).toHaveAttribute('href', '/organization?tab=employees');
    vi.mocked(getEmployeeByName).mockRejectedValueOnce(new Error('offline')).mockResolvedValue({ id: 'emp_2' } as never);
    cleanup();
    renderPage('/personas/Worker');
    fireEvent.click(await screen.findByRole('button', { name: 'Retry' }));
    expect(await screen.findByTestId('location')).toHaveTextContent('/employees/emp_2');
  });

  it('keeps list filters, hashes and router state when opening a retired collection URL', () => {
    expect(renderAt({ pathname: '/events', search: '?source=signals&page=3&vesselId=vsl_1', hash: '#filters', state: { from: 'inbox' } }))
      .toBe('/activity?source=events&page=3&vesselId=vsl_1#filters');
    expect(screen.getByTestId('state').textContent).toBe('{"from":"inbox"}');
  });

  it('link helpers build the new tab URLs', () => {
    expect(cliPermissionsHref()).toBe('/server?tab=security&part=cli-permissions');
    expect(cliPermissionsHref({ requestId: 'cpr_1', section: 'rules' })).toBe('/server?tab=security&part=cli-permissions&section=rules&request=cpr_1');
    expect(blackBoxHref()).toBe('/missions?tab=blackbox');
    expect(blackBoxHref('entries', { path: 'src/a b', vesselId: null, tab: 'x' })).toBe('/missions?tab=blackbox&bbtab=entries&path=src%2Fa+b');
  });

  it('AppRoutes.tsx keeps only the redirects of the retired-address table', () => {
    const app = readFileSync('./src/AppRoutes.tsx', 'utf8');
    const redirects = [...app.matchAll(/<Route path="([^"]+)" element=\{<\w*Redirect/g)].map((match) => match[1]);
    expect(redirects.sort()).toEqual(['ask', 'ask/:conversationId', 'personas', 'personas/:name', 'planning', 'planning/:id', 'signals', 'signals/:id']);
  });
});
