import { describe, expect, it } from 'vitest';
import type { HarborAsset } from '../api/types';
import { detectPlatform, orderAssets } from './os';

const assets: HarborAsset[] = [
  { Os: 'Linux', Arch: 'x64', Name: 'armada-harbor_2.0.0_amd64.deb', Url: 'u1', SizeBytes: 1, Kind: 'deb' },
  { Os: 'Linux', Arch: 'x64', Name: 'armada-harbor-2.0.0-1.x86_64.rpm', Url: 'u2', SizeBytes: 1, Kind: 'rpm' },
  { Os: 'Linux', Arch: 'arm64', Name: 'armada-harbor_2.0.0_arm64.deb', Url: 'u3', SizeBytes: 1, Kind: 'deb' },
  { Os: 'Windows', Arch: 'arm64', Name: 'armada-harbor-2.0.0-win-arm64.exe', Url: 'u4', SizeBytes: 1, Kind: 'installer' },
  { Os: 'Windows', Arch: 'x64', Name: 'armada-harbor-2.0.0-win-x64.exe', Url: 'u5', SizeBytes: 1, Kind: 'installer' },
  { Os: 'macOS', Arch: 'x64', Name: 'armada-harbor-2.0.0-osx-x64.dmg', Url: 'u6', SizeBytes: 1, Kind: 'dmg' },
  { Os: 'macOS', Arch: 'arm64', Name: 'armada-harbor-2.0.0-osx-arm64.dmg', Url: 'u7', SizeBytes: 1, Kind: 'dmg' },
];

describe('detectPlatform', () => {
  it('prefers userAgentData', () => {
    expect(detectPlatform({ userAgent: 'Mozilla/5.0 (X11; Linux x86_64)', userAgentData: { platform: 'Windows', mobile: false } }).os).toBe('Windows');
  });
  it('reads the user agent string', () => {
    expect(detectPlatform({ userAgent: 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7)' })).toEqual({ os: 'macOS', mobile: false, arch: null });
    expect(detectPlatform({ userAgent: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)' }).arch).toBe('x64');
    expect(detectPlatform({ userAgent: 'Mozilla/5.0 (X11; Linux aarch64)' })).toEqual({ os: 'Linux', mobile: false, arch: 'arm64' });
  });
  it('treats phones as having no desktop OS', () => {
    expect(detectPlatform({ userAgent: 'Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) Mobile' })).toEqual({ os: null, mobile: true, arch: null });
    expect(detectPlatform({ userAgent: 'Mozilla/5.0 (Linux; Android 14) Mobile', userAgentData: { platform: 'Android', mobile: true } }).os).toBeNull();
  });
});

describe('orderAssets', () => {
  it('puts the visitor OS first and keeps both macOS builds, Apple Silicon first', () => {
    const groups = orderAssets(assets, { os: 'macOS', mobile: false, arch: null });
    expect(groups.map((g) => g.os)).toEqual(['macOS', 'Windows', 'Linux']);
    expect(groups[0].current).toBe(true);
    expect(groups[0].assets.map((a) => a.Arch)).toEqual(['arm64', 'x64']);
  });

  it('orders Windows first for a Windows visitor, x64 before arm64', () => {
    const groups = orderAssets(assets, { os: 'Windows', mobile: false, arch: 'x64' });
    expect(groups.map((g) => g.os)).toEqual(['Windows', 'macOS', 'Linux']);
    expect(groups[0].assets[0].Name).toContain('win-x64');
  });

  it('puts the detected architecture first for Linux, then deb before rpm', () => {
    const groups = orderAssets(assets, { os: 'Linux', mobile: false, arch: 'arm64' });
    expect(groups[0].os).toBe('Linux');
    expect(groups[0].assets.map((a) => a.Name)).toEqual([
      'armada-harbor_2.0.0_arm64.deb', 'armada-harbor_2.0.0_amd64.deb', 'armada-harbor-2.0.0-1.x86_64.rpm',
    ]);
  });

  it('uses the default order when the OS is unknown', () => {
    const groups = orderAssets(assets, { os: null, mobile: true, arch: null });
    expect(groups.map((g) => g.os)).toEqual(['macOS', 'Windows', 'Linux']);
    expect(groups.some((g) => g.current)).toBe(false);
  });
});
