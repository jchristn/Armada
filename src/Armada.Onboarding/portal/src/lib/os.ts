import type { HarborAsset, HarborOs } from '../api/types';

/** What the portal can tell about the visitor's computer. */
export interface VisitorPlatform {
  /** Desktop OS that Harbor runs on, or null for phones, tablets and unknown systems. */
  os: HarborOs | null;
  /** True on a phone or tablet. */
  mobile: boolean;
  /** `arm64` or `x64` when the browser says so; null when it cannot be told (always the case for macOS). */
  arch: 'arm64' | 'x64' | null;
}

interface UserAgentDataLike {
  platform?: string;
  mobile?: boolean;
}

interface NavigatorLike {
  userAgent?: string;
  userAgentData?: UserAgentDataLike;
}

/** Reads the OS from `navigator.userAgentData` when present, otherwise from the user agent string. */
export function detectPlatform(nav: NavigatorLike = typeof navigator !== 'undefined' ? navigator as NavigatorLike : {}): VisitorPlatform {
  const ua = nav.userAgent ?? '';
  const hint = nav.userAgentData?.platform ?? '';
  const mobile = Boolean(nav.userAgentData?.mobile) || /Android|iPhone|iPad|iPod|Mobile/i.test(ua);

  let os: HarborOs | null = null;
  if (/^(Android|iOS|Chrome OS|ChromeOS)$/i.test(hint) || /Android|iPhone|iPad|iPod|CrOS/i.test(ua)) {
    os = null;
  } else if (/mac/i.test(hint) || /Macintosh|Mac OS X/i.test(ua)) {
    os = 'macOS';
  } else if (/win/i.test(hint) || /Windows/i.test(ua)) {
    os = 'Windows';
  } else if (/linux/i.test(hint) || /Linux|X11/i.test(ua)) {
    os = 'Linux';
  }

  let arch: 'arm64' | 'x64' | null = null;
  if (os === 'Windows' || os === 'Linux') {
    if (/arm64|aarch64|ARM;/i.test(ua)) arch = 'arm64';
    else if (/x86_64|x64|Win64|WOW64|amd64/i.test(ua)) arch = 'x64';
  }

  return { os, mobile: os === null && mobile, arch };
}

const OS_ORDER: HarborOs[] = ['macOS', 'Windows', 'Linux'];
const KIND_ORDER = ['dmg', 'installer', 'deb', 'rpm'];

function archRank(asset: HarborAsset, os: HarborOs, preferred: 'arm64' | 'x64' | null): number {
  // Most Macs sold since 2020 are Apple Silicon, so arm64 leads for macOS; elsewhere x64 leads unless told otherwise.
  const first = preferred ?? (os === 'macOS' ? 'arm64' : 'x64');
  return asset.Arch === first ? 0 : 1;
}

function kindRank(asset: HarborAsset): number {
  const index = KIND_ORDER.indexOf((asset.Kind ?? '').toLowerCase());
  return index < 0 ? KIND_ORDER.length : index;
}

/** A group of downloads for one OS. */
export interface AssetGroup {
  os: HarborOs;
  assets: HarborAsset[];
  /** True for the visitor's own OS. */
  current: boolean;
}

/** Groups assets by OS, the visitor's OS first, then macOS, Windows, Linux. */
export function orderAssets(assets: HarborAsset[], platform: VisitorPlatform): AssetGroup[] {
  const osOrder = platform.os ? [platform.os, ...OS_ORDER.filter((o) => o !== platform.os)] : OS_ORDER;
  const groups: AssetGroup[] = [];
  for (const os of osOrder) {
    const inOs = assets.filter((a) => a.Os === os);
    if (inOs.length === 0) continue;
    const preferred = os === platform.os ? platform.arch : null;
    inOs.sort((a, b) =>
      archRank(a, os, preferred) - archRank(b, os, preferred)
      || kindRank(a) - kindRank(b)
      || a.Name.localeCompare(b.Name));
    groups.push({ os, assets: inOs, current: os === platform.os });
  }
  return groups;
}

/** Human label for an asset, for example "Apple Silicon (arm64) disk image". */
export function assetLabel(asset: HarborAsset): string {
  const arch = asset.Os === 'macOS'
    ? (asset.Arch === 'arm64' ? 'Apple Silicon' : 'Intel')
    : (asset.Arch === 'arm64' ? 'ARM64' : 'x64');
  const kind = (asset.Kind ?? '').toLowerCase();
  const kindLabel = kind === 'dmg' ? 'disk image'
    : kind === 'installer' ? 'installer'
    : kind === 'deb' ? '.deb package (Debian, Ubuntu)'
    : kind === 'rpm' ? '.rpm package (Fedora, RHEL)'
    : kind || 'download';
  return `${arch} ${kindLabel}`;
}
