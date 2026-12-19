import type { PackageRegistry, RegistryKeyStatus, RegistryKeyWindow, RegistryKind, RegistryPackage, RegistryProbeResult, RegistryVersionState } from 'armada-ai-client/types/models';
import type { BadgeIcon, BadgeTone } from './badgeTypes';
import type { Translate } from './deploymentApprovalLabel';
import { dateField, endOfDay } from './secrets';

// Registries that packages are published to: the words for them, what a publish there makes permanent, and the form of one.
// Shared by the clients. Pure; every string is an English catalog key.

export const REGISTRIES_PATH = '/delivery?tab=registries';

export function registryHref(id: string): string {
  return `/registries/${encodeURIComponent(id)}`;
}

export const REGISTRY_KINDS: readonly RegistryKind[] = ['NuGet', 'Npm', 'PyPi', 'Oci', 'GitHubReleases', 'VsCodeMarketplace', 'OpenVsx'];

/** Names of the kinds. All but one are proper names, which read the same in every language. */
export const REGISTRY_KIND_TEXT: Record<RegistryKind, string> = {
  NuGet: 'NuGet', Npm: 'npm', PyPi: 'PyPI', Oci: 'Container registry', GitHubReleases: 'GitHub Releases', VsCodeMarketplace: 'Visual Studio Code Marketplace', OpenVsx: 'Open VSX',
};

/** The public address of each kind, to start the form with. */
export const REGISTRY_DEFAULT_URL: Record<RegistryKind, string> = {
  NuGet: 'https://api.nuget.org/v3/index.json', Npm: 'https://registry.npmjs.org', PyPi: 'https://pypi.org/simple/', Oci: 'https://registry-1.docker.io', GitHubReleases: 'https://api.github.com',
  VsCodeMarketplace: 'https://marketplace.visualstudio.com', OpenVsx: 'https://open-vsx.org',
};

/** Where a kind takes uploads, when that is not the address it serves from. */
export const REGISTRY_DEFAULT_PUBLISH_URL: Partial<Record<RegistryKind, string>> = { PyPi: 'https://upload.pypi.org/legacy/' };

/** What the built files of a kind are usually called. */
export const REGISTRY_ARTIFACT_EXAMPLE: Record<RegistryKind, string> = { NuGet: 'Acme.Widgets.*.nupkg', Npm: 'acme-widgets-*.tgz', PyPi: 'acme_widgets-*', Oci: 'acme-widgets-*.tar', GitHubReleases: '*.zip', VsCodeMarketplace: '*.vsix', OpenVsx: '*.vsix' };

/** The files that a package of this name is usually built into, or an empty text where the kind has no convention. */
export function suggestedArtifact(kind: RegistryKind, name: string): string {
  const plain = name.trim();
  if (!plain) return '';
  if (kind === 'NuGet') return `${plain}.*.nupkg`;
  if (kind === 'Npm') return `${plain.replace(/^@/, '').replace('/', '-')}-*.tgz`;
  if (kind === 'PyPi') return `${plain.replace(/[-.]+/g, '_').toLowerCase()}-*`;
  return kind === 'VsCodeMarketplace' || kind === 'OpenVsx' ? '*.vsix' : '';
}

/** A package under a new name. Its files follow the name until somebody writes them. */
export function withPackageName(kind: RegistryKind, entry: Pick<RegistryPackage, 'package' | 'artifactPattern'>, name: string): Pick<RegistryPackage, 'package' | 'artifactPattern'> {
  const followed = !entry.artifactPattern || entry.artifactPattern === suggestedArtifact(kind, entry.package);
  return { package: name, artifactPattern: followed ? suggestedArtifact(kind, name) : entry.artifactPattern };
}

/** The variable that the publish command of a kind reads its key from. */
export const REGISTRY_KEY_VARIABLE: Record<RegistryKind, string> = {
  NuGet: 'NUGET_API_KEY', Npm: 'NPM_TOKEN', PyPi: 'TWINE_PASSWORD', Oci: 'REGISTRY_AUTH', GitHubReleases: 'GH_TOKEN', VsCodeMarketplace: 'VSCE_PAT', OpenVsx: 'OVSX_PAT',
};

const NEVER_AGAIN = 'A version of this package can never be replaced or published a second time, even after it is deleted.';

/** What a publish to a kind makes permanent. */
export const REGISTRY_PERMANENCE_TEXT: Record<RegistryKind, string> = {
  NuGet: NEVER_AGAIN, Npm: NEVER_AGAIN, VsCodeMarketplace: NEVER_AGAIN, OpenVsx: NEVER_AGAIN,
  PyPi: 'A file of this package can never be replaced or uploaded a second time, even after it is deleted.',
  Oci: 'A container tag can be moved, but whoever pulled the image keeps it.',
  GitHubReleases: 'A release can be deleted, but whoever downloaded a file keeps it.',
};

/** What a release without a registry makes permanent. */
export const TAG_PERMANENCE_TEXT = 'A pushed tag can be fetched by anybody who reads the repository.';

export interface PermanenceLine { kind: RegistryKind | null; name: string; text: string }

/** One line for each kind of registry that a release goes to (texts are catalog keys). */
export function permanenceLines(registries: readonly Pick<PackageRegistry, 'kind'>[]): PermanenceLine[] {
  const kinds = [...new Set(registries.map((registry) => registry.kind))];
  if (kinds.length === 0) return [{ kind: null, name: 'Git tag', text: TAG_PERMANENCE_TEXT }];
  return kinds.map((kind) => ({ kind, name: REGISTRY_KIND_TEXT[kind] ?? kind, text: REGISTRY_PERMANENCE_TEXT[kind] ?? NEVER_AGAIN }));
}

/** How the registry takes a version back, when a withdrawal is approved. */
export const REGISTRY_WITHDRAWAL_TEXT: Record<RegistryKind, string> = {
  NuGet: 'It is unlisted: searches hide it, and an exact version still installs.',
  Npm: 'It is marked deprecated: installing it shows a warning.',
  PyPi: 'It is yanked: only an exact version still installs.',
  Oci: 'The tag is deleted.',
  GitHubReleases: 'The release is deleted.',
  VsCodeMarketplace: 'The extension is unpublished.',
  OpenVsx: 'Armada cannot do it. Ask the registry to remove the version.',
};

/** How long the key has. */
export const KEY_WINDOW_BADGE: Record<RegistryKeyWindow, { text: string; tone: BadgeTone; icon: BadgeIcon }> = {
  None: { text: 'No expiry entered', tone: 'info', icon: 'info' },
  Fine: { text: 'Good', tone: 'success', icon: 'check' },
  Notice: { text: 'Expires soon', tone: 'warning', icon: 'clock' },
  Decision: { text: 'Expires in days', tone: 'failed', icon: 'clock' },
  Expired: { text: 'Expired', tone: 'failed', icon: 'x' },
};

export function keyBadge(registry: Pick<PackageRegistry, 'secretId' | 'key' | 'keyState'>): { text: string; tone: BadgeTone; icon: BadgeIcon } {
  if (!registry.secretId) return { text: 'No key', tone: 'info', icon: 'info' };
  if ((registry.key?.state ?? registry.keyState) === 'Suspect') return { text: 'Refused by the registry', tone: 'failed', icon: 'x' };
  return KEY_WINDOW_BADGE[registry.key?.window ?? 'None'];
}

/** What an expiring or refused key does to releases. */
export function keyBlocksText(t: Translate, key: Pick<RegistryKeyStatus, 'blockedReleaseIds' | 'window' | 'state'>): string {
  const count = key.blockedReleaseIds.length;
  const stops = key.window === 'Expired' || key.state === 'Suspect';
  if (count === 0) return stops ? t('Every release to these registries stops before it publishes, until the key is replaced. None is under way now.') : t('No release under way needs it.');
  return stops ? t('{count, plural, one {# release under way is blocked by it:} other {# releases under way are blocked by it:}}', { count })
    : t('{count, plural, one {# release under way is blocked when it expires:} other {# releases under way are blocked when it expires:}}', { count });
}

/** What a registry says about a version. */
export const PROBE_BADGE: Record<RegistryVersionState, { text: string; tone: BadgeTone; icon: BadgeIcon }> = {
  Absent: { text: 'Free', tone: 'success', icon: 'check' },
  Present: { text: 'Published already', tone: 'warning', icon: 'info' },
  Withdrawn: { text: 'Withdrawn', tone: 'warning', icon: 'info' },
  NeedsCredential: { text: 'Needs a key to answer', tone: 'warning', icon: 'info' },
  Unreachable: { text: 'No answer', tone: 'failed', icon: 'x' },
};

/** What a probe found, in one or two sentences. */
export function probeText(t: Translate, result: Pick<RegistryProbeResult, 'state' | 'package' | 'version' | 'packageExists' | 'removedForever'>): string {
  const what = { package: result.package, version: result.version };
  if (result.removedForever) return t('The registry removed {{package}} {{version}} and never lets that number be published again.', what);
  if (result.state === 'Present') return t('{{package}} {{version}} is at the registry. That number cannot be published again.', what);
  if (result.state === 'Withdrawn') return t('{{package}} {{version}} was published and then withdrawn. That number stays used.', what);
  if (result.state === 'NeedsCredential') return t('The registry does not say anything about {{package}} without a key it accepts.', what);
  if (result.state === 'Unreachable') return t('The registry did not answer, so nothing is known about {{package}} {{version}}.', what);
  return result.packageExists === false ? t('{{version}} is free, and the registry does not know {{package}} yet. Publishing it would take the name for good.', what) : t('{{package}} {{version}} is not at the registry, so it can be published.', what);
}

/** What a person types for a registry. */
export interface RegistryDraft {
  name: string;
  kind: RegistryKind;
  url: string;
  publishUrl: string;
  secretId: string;
  keyReach: string;
  /** Dates such as 2027-01-31, or empty. */
  keyIssued: string;
  keyExpires: string;
  brokered: boolean;
  enabled: boolean;
  packages: RegistryPackage[];
}

export function registryDraft(registry?: PackageRegistry | null): RegistryDraft {
  return {
    name: registry?.name ?? '', kind: registry?.kind ?? 'NuGet', url: registry?.url ?? REGISTRY_DEFAULT_URL.NuGet, publishUrl: registry?.publishUrl ?? '', secretId: registry?.secretId ?? '',
    keyReach: registry?.keyReach ?? '', keyIssued: dateField(registry?.keyIssuedUtc), keyExpires: dateField(registry?.keyExpiresUtc), brokered: registry?.brokered ?? false, enabled: registry?.enabled ?? true,
    packages: registry?.packages.map((entry) => ({ ...entry })) ?? [],
  };
}

/** The draft with another kind; an address nobody changed follows it. */
export function withKind(draft: RegistryDraft, kind: RegistryKind): RegistryDraft {
  const push = (of: RegistryKind) => REGISTRY_DEFAULT_PUBLISH_URL[of] ?? '';
  return { ...draft, kind, publishUrl: draft.publishUrl.trim() === push(draft.kind) ? push(kind) : draft.publishUrl, url: draft.url === REGISTRY_DEFAULT_URL[draft.kind] || !draft.url.trim() ? REGISTRY_DEFAULT_URL[kind] : draft.url };
}

/** The first problem (English, translate with t()), or null. */
export function registryDraftError(draft: RegistryDraft): string | null {
  if (!draft.name.trim()) return 'Give it a name.';
  if (!draft.url.trim()) return 'Enter the address of the registry.';
  if (draft.packages.some((entry) => !entry.vesselId || !entry.package.trim() || !entry.artifactPattern.trim())) return 'Each package needs a vessel, a name and its files.';
  return null;
}

/** The registry to send: the stored one with the fields of the form, so nothing the form does not show is lost. */
export function registryBody(draft: RegistryDraft, stored?: PackageRegistry | null): Partial<PackageRegistry> {
  const text = (value: string) => value.trim() || null;
  return {
    ...(stored ?? {}), key: undefined, name: draft.name.trim(), kind: draft.kind, url: draft.url.trim(), publishUrl: text(draft.publishUrl), secretId: draft.secretId || null, keyReach: text(draft.keyReach),
    keyIssuedUtc: draft.keyIssued === dateField(stored?.keyIssuedUtc) ? stored?.keyIssuedUtc ?? null : !draft.keyIssued ? null : new Date(`${draft.keyIssued}T00:00:00`).toISOString(),
    keyExpiresUtc: draft.keyExpires === dateField(stored?.keyExpiresUtc) ? stored?.keyExpiresUtc ?? null : endOfDay(draft.keyExpires) ?? null,
    brokered: draft.brokered, enabled: draft.enabled,
    packages: draft.packages.map((entry) => ({ ...entry, package: entry.package.trim(), artifactPattern: entry.artifactPattern.trim() })),
  };
}
