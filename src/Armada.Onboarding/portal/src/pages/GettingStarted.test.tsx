import { afterEach, describe, expect, it, vi } from 'vitest';
import { screen } from '@testing-library/react';
import { GettingStarted } from './GettingStarted';
import { mockFetch, renderPage, userSession } from '../test/utils';

const downloads = {
  Version: '2.0.0', ReleaseUrl: 'https://github.com/jchristn/Armada/releases/tag/v2.0.0', PublishedUtc: '2026-12-01T00:00:00Z', FetchedUtc: null,
  ChecksumsUrl: 'https://example.com/SHA256SUMS',
  Assets: [
    { Os: 'Windows', Arch: 'x64', Name: 'armada-harbor-2.0.0-win-x64.exe', Url: 'w', SizeBytes: 10, Kind: 'installer' },
    { Os: 'macOS', Arch: 'x64', Name: 'armada-harbor-2.0.0-osx-x64.dmg', Url: 'mx', SizeBytes: 10, Kind: 'dmg' },
    { Os: 'macOS', Arch: 'arm64', Name: 'armada-harbor-2.0.0-osx-arm64.dmg', Url: 'ma', SizeBytes: 10, Kind: 'dmg' },
  ],
};

const mac = { os: 'macOS' as const, mobile: false, arch: null };

describe('GettingStarted', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('pairs a Harbor without handing out a token', async () => {
    const calls = mockFetch({ 'GET /harbor/downloads': { body: downloads } });
    renderPage(<GettingStarted platform={mac} />, { session: { session: userSession } });

    expect(screen.getByDisplayValue('https://admiral.example.com')).toBeInTheDocument();
    expect(screen.getByDisplayValue('wss://admiral.example.com/v1.0/harbor/connect')).toBeInTheDocument();
    expect(screen.getByText('Pair This Harbor')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /credential/i })).not.toBeInTheDocument();
    await screen.findAllByTestId('harbor-asset');
    expect(calls.some((c) => c.path === '/credentials')).toBe(false);
  });

  it('says that secrets stay on the Harbor', () => {
    mockFetch({ 'GET /harbor/downloads': { body: downloads } });
    renderPage(<GettingStarted platform={mac} />, { session: { session: userSession } });
    expect(screen.getByRole('heading', { name: 'Your secrets stay on your Harbor' })).toBeInTheDocument();
    expect(screen.getByText(/our servers get its name and never its value/)).toBeInTheDocument();
  });

  it('names the built-in executive and offers to create a first one', async () => {
    mockFetch({ 'GET /harbor/downloads': { body: downloads }, 'GET /executives': { body: { BuiltInName: 'Armada', Others: 0 } } });
    renderPage(<GettingStarted platform={mac} />, { session: { session: userSession } });
    expect(await screen.findByRole('link', { name: 'Talk to Armada' })).toHaveAttribute('href', 'https://admiral.example.com/dashboard/ask');
    expect(screen.getByRole('link', { name: 'Create your first executive' })).toHaveAttribute('href', 'https://admiral.example.com/dashboard/executives/new');
  });

  it('offers another executive to an account that has one, and still reads well when the list fails', async () => {
    mockFetch({ 'GET /harbor/downloads': { body: downloads }, 'GET /executives': { body: { BuiltInName: 'Armada', Others: 2 } } });
    const { unmount } = renderPage(<GettingStarted platform={mac} />, { session: { session: userSession } });
    expect(await screen.findByRole('link', { name: 'Create another executive' })).toBeInTheDocument();
    unmount();

    mockFetch({ 'GET /harbor/downloads': { body: downloads }, 'GET /executives': { status: 502, body: { Message: 'down' } } });
    renderPage(<GettingStarted platform={mac} />, { session: { session: userSession } });
    await screen.findAllByTestId('harbor-asset');
    expect(screen.getByText(/starts with one that everyone/)).toBeInTheDocument();
    expect(screen.queryByText('down')).not.toBeInTheDocument();
  });

  it('lists macOS downloads first for a Mac, both builds, with the checksums link', async () => {
    mockFetch({ 'GET /harbor/downloads': { body: downloads } });
    renderPage(<GettingStarted platform={mac} />, { session: { session: userSession } });
    const links = await screen.findAllByTestId('harbor-asset');
    expect(links.map((l) => l.getAttribute('href'))).toEqual(['ma', 'mx', 'w']);
    expect(screen.getByText(/Apple Silicon for a Mac with an M-series chip/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'SHA256 checksums' })).toHaveAttribute('href', 'https://example.com/SHA256SUMS');
  });

  it('shows only the releases link when the download list fails', async () => {
    mockFetch({ 'GET /harbor/downloads': { status: 502, body: { Message: 'GitHub is unavailable.' } } });
    renderPage(<GettingStarted platform={mac} />, { session: { session: userSession } });
    expect(await screen.findByText(/download list is not available/)).toBeInTheDocument();
    expect(screen.queryAllByTestId('harbor-asset')).toHaveLength(0);
    expect(screen.getByRole('link', { name: 'All releases' })).toBeInTheDocument();
  });

  it('says that a restricted account cannot pair, and asks for no executives', async () => {
    const calls = mockFetch({ 'GET /harbor/downloads': { body: downloads } });
    renderPage(<GettingStarted platform={mac} />, { session: { session: { ...userSession, Restricted: true, AccountState: 'Suspended' } } });
    expect(screen.getByText(/cannot be paired while the account is suspended/)).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /executive/ })).not.toBeInTheDocument();
    await screen.findAllByTestId('harbor-asset');
    expect(calls.some((c) => c.path === '/executives')).toBe(false);
  });
});
