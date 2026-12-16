import { afterEach, describe, expect, it, vi } from 'vitest';
import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { GettingStarted } from './GettingStarted';
import { mockFetch, renderPage, userSession } from '../test/utils';

const downloads = {
  Version: '1.8.0', ReleaseUrl: 'https://github.com/jchristn/Armada/releases/tag/v1.8.0', PublishedUtc: '2026-12-01T00:00:00Z', FetchedUtc: null,
  ChecksumsUrl: 'https://example.com/SHA256SUMS',
  Assets: [
    { Os: 'Windows', Arch: 'x64', Name: 'armada-harbor-1.8.0-win-x64.exe', Url: 'w', SizeBytes: 10, Kind: 'installer' },
    { Os: 'macOS', Arch: 'x64', Name: 'armada-harbor-1.8.0-osx-x64.dmg', Url: 'mx', SizeBytes: 10, Kind: 'dmg' },
    { Os: 'macOS', Arch: 'arm64', Name: 'armada-harbor-1.8.0-osx-arm64.dmg', Url: 'ma', SizeBytes: 10, Kind: 'dmg' },
  ],
};

const mac = { os: 'macOS' as const, mobile: false, arch: null };

describe('GettingStarted', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('creates a Harbor credential and shows the token once with a warning', async () => {
    const user = userEvent.setup();
    const calls = mockFetch({
      'GET /harbor/downloads': { body: downloads },
      'POST /credentials': { body: { Id: 'crd_1', Name: 'Harbor on macOS', BearerToken: 'tok_secret_value' } },
    });
    renderPage(<GettingStarted platform={mac} />, { session: { session: userSession } });

    expect(screen.getByDisplayValue('https://admiral.example.com')).toBeInTheDocument();
    expect(screen.getByDisplayValue('wss://admiral.example.com/v1.0/harbor/connect')).toBeInTheDocument();
    expect(screen.queryByDisplayValue('tok_secret_value')).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /Create credential "Harbor on macOS"/ }));

    expect(await screen.findByDisplayValue('tok_secret_value')).toBeInTheDocument();
    expect(screen.getByText(/You will not see this again/)).toBeInTheDocument();
    expect(calls.find((c) => c.path === '/credentials')!.body).toEqual({ Name: 'Harbor on macOS' });
    expect(screen.queryByRole('button', { name: /Create credential/ })).not.toBeInTheDocument();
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

  it('does not offer credential creation while restricted', async () => {
    mockFetch({ 'GET /harbor/downloads': { body: downloads } });
    renderPage(<GettingStarted platform={mac} />, { session: { session: { ...userSession, Restricted: true, AccountState: 'Suspended' } } });
    expect(screen.queryByRole('button', { name: /Create credential/ })).not.toBeInTheDocument();
    expect(screen.getByText(/Credentials cannot be created/)).toBeInTheDocument();
  });
});
