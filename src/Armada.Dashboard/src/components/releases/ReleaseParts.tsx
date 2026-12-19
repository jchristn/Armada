import { Link } from 'react-router-dom';
import type { PackageRegistry, ReleaseApprovalLine, ReleaseChange } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { permanenceLines, registryHref } from '../../lib/registries';
import './Releases.css';

const SHOWN = 12;
const GROUPS: readonly { kind: ReleaseApprovalLine['kind']; title: string }[] = [
  { kind: 'Breaking', title: 'Breaks callers' }, { kind: 'Feature', title: 'New' }, { kind: 'Fix', title: 'Fixed' }, { kind: 'Other', title: 'Other changes' },
];

/** What a release cannot take back, one line for each place it goes to. */
export function PermanenceNote({ registries, packages, firstRelease, fallback }: { registries: readonly PackageRegistry[] | null; packages: readonly ReleaseApprovalLine[]; firstRelease: boolean; fallback?: string | null }) {
  const { t } = useLocale();
  const ids = [...new Set(packages.map((line) => line.reference))];
  const known = (registries ?? []).filter((registry) => ids.includes(registry.id));
  // Until every place is known the server's own sentence stands: a part of it would claim too little.
  const complete = registries !== null && known.length === ids.length;
  return (
    <div className="alert alert-warning release-permanence" role="note">
      <strong>{t('What cannot be undone')}</strong>
      {complete ? <ul>{permanenceLines(known).map((line) => <li key={line.name}><strong>{t(line.name)}:</strong> {t(line.text)}</li>)}
        {firstRelease && packages.length > 0 && <li>{t('This is the first release. It takes these names for good: {{names}}.', { names: [...new Set(packages.map((line) => line.label))].join(', ') })}</li>}</ul>
        : <p>{fallback}</p>}
    </div>
  );
}

/** The packages of a release with the registry of each. */
export function PackageTargets({ packages, registries }: { packages: readonly ReleaseApprovalLine[]; registries: readonly PackageRegistry[] | null }) {
  const { t } = useLocale();
  if (packages.length === 0) return <>{t('To no registry. It makes a tag.')}</>;
  return (
    <ul className="plain-list">
      {packages.map((line) => (
        <li key={`${line.reference}:${line.label}`}><code>{line.label}</code> {t('to')} {line.reference ? <Link to={registryHref(line.reference)}>{registries?.find((registry) => registry.id === line.reference)?.name ?? line.detail ?? line.reference}</Link> : line.detail}</li>
      ))}
    </ul>
  );
}

/** The changes since the last release, the ones that break callers first. */
export function ReleaseChanges({ changes, unlisted = 0 }: { changes: readonly Pick<ReleaseChange, 'kind' | 'subject' | 'commitHash'>[]; unlisted?: number }) {
  const { t } = useLocale();
  if (changes.length === 0) return <p className="text-dim">{t('No change was found.')}</p>;
  return (
    <div className="release-changes">
      {GROUPS.map(({ kind, title }) => {
        const rows = changes.filter((change) => change.kind === kind);
        if (rows.length === 0) return null;
        const item = (change: (typeof rows)[number]) => <li key={`${change.commitHash}:${change.subject}`}>{change.subject} {change.commitHash && <code className="text-dim">{change.commitHash.slice(0, 8)}</code>}</li>;
        return (
          <div key={kind}>
            <strong>{t(title)} ({rows.length})</strong>
            <ul>{rows.slice(0, SHOWN).map(item)}</ul>
            {rows.length > SHOWN && <details><summary>{t('and {{count}} more', { count: rows.length - SHOWN })}</summary><ul>{rows.slice(SHOWN).map(item)}</ul></details>}
          </div>
        );
      })}
      {unlisted > 0 && <p className="text-dim">{t('{count, plural, one {# more change is not listed here.} other {# more changes are not listed here.}}', { count: unlisted })}</p>}
    </div>
  );
}
