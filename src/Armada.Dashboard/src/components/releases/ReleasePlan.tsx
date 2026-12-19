import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { previewAuthority } from 'armada-ai-client';
import type { ContainmentStatement, PackageRegistry, ReleasePreview } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { commandLabel, conditionFix, conditionText } from '../../lib/releases';
import { containmentText } from '../../lib/serverWords';
import ApprovalFacts, { type ApprovalFact } from '../approvals/ApprovalFacts';
import { PackageTargets, PermanenceNote, ReleaseChanges } from './ReleaseParts';

/** Everything a release would do, before anybody starts it: the number, where it goes, what stays for good, the commands and what is missing. */
export default function ReleasePlan({ preview, registries, checklist = true }: { preview: ReleasePreview; registries: readonly PackageRegistry[] | null; checklist?: boolean }) {
  const { t } = useLocale();
  const { proposal, employeeId } = preview;
  const usesKeys = preview.secrets.length > 0;
  const [containment, setContainment] = useState<ContainmentStatement | null>(null);
  useEffect(() => {
    if (!usesKeys || !employeeId) return undefined;
    let active = true;
    // The same statement in the reader's language; the one of the preview is English.
    previewAuthority(employeeId).then((found) => { if (active) setContainment(found.containment); }).catch(() => undefined);
    return () => { active = false; };
  }, [usesKeys, employeeId]);
  const registry = (id: string | null | undefined) => registries?.find((entry) => entry.id === id);
  const open = preview.conditions.filter((condition, index, all) => !condition.holds && all.findIndex((other) => other.condition === condition.condition && (other.registryId === condition.registryId || condition.condition === 'SeparateEmployees')) === index);
  const facts: ApprovalFact[] = [];
  if (proposal) {
    facts.push({ key: 'version', label: t('Version'), value: <><strong>{proposal.version}</strong> <span className="text-dim">{proposal.currentVersion ? t('after {{version}}', { version: proposal.currentVersion }) : t('the first one')}. {t('A person picks the final number before anything is built.')}</span></> });
    facts.push({ key: 'commit', label: t('Commit'), value: <code>{proposal.commitHash.slice(0, 12)}</code> });
  }
  if (preview.tagName) facts.push({ key: 'tag', label: t('Tag'), value: <code>{preview.tagName}</code> });
  facts.push({ key: 'where', label: t('Where it goes'), value: <PackageTargets packages={preview.packages} registries={registries} /> });
  if (preview.files.length > 0) facts.push({ key: 'files', label: t('Files that change'), value: <code>{preview.files.map((line) => line.label).join(', ')}</code> });
  if (usesKeys) facts.push({ key: 'keys', label: t('Keys it uses'), value: (
    <ul className="plain-list">{preview.secrets.map((secret) => (
      <li key={secret.registryId}>{secret.secretName ?? '-'} ({registry(secret.registryId)?.name ?? secret.registryId}), {secret.variable ? t('in the variable {{variable}}', { variable: secret.variable }) : t('used by Armada itself')}{secret.keyReach && <div className="text-dim">{t('The key reaches: {{reach}}', { reach: secret.keyReach })}</div>}</li>
    ))}</ul>
  ) });
  if (usesKeys) facts.push({ key: 'containment', label: t('What protects the key'), value: containment ? containmentText(t, containment) : preview.containment });
  if (preview.dependents.length > 0) facts.push({ key: 'dependents', label: t('Repositories updated after it'), value: <ul className="plain-list">{preview.dependents.map((entry) => <li key={entry.vesselId}><Link to={`/vessels/${encodeURIComponent(entry.vesselId)}`}>{entry.name}</Link> {entry.detail && <span className="text-dim">{entry.detail}</span>}</li>)}</ul> });

  return (
    <div>
      {proposal && proposal.totalChanges === 0 && <p className="alert alert-info" role="note">{t('Nothing changed since the last release, so there is nothing to release.')}</p>}
      {checklist && open.length > 0 && (
        <div className="alert alert-error">
          <strong>{t('Not ready yet')}</strong>
          <ul className="plain-list">{open.map((condition) => {
            const fix = conditionFix(condition, { vesselId: preview.vesselId, employeeId: preview.employeeId, secretId: registry(condition.registryId)?.secretId });
            return <li key={`${condition.condition}:${condition.registryId ?? ''}`}>{conditionText(t, condition, registry(condition.registryId)?.name ?? '')} {fix && <Link to={fix.href}>{t(fix.label)}</Link>}</li>;
          })}</ul>
        </div>
      )}
      <ApprovalFacts facts={facts} />
      <PermanenceNote registries={registries} packages={preview.packages} firstRelease={preview.firstRelease} fallback={preview.permanenceNote} />
      {proposal && proposal.changes.length > 0 && <details className="ask-confirm-details"><summary>{t(proposal.currentVersion ? '{count, plural, one {# change since the last release} other {# changes since the last release}}' : '{count, plural, one {# change in this first release} other {# changes in this first release}}', { count: proposal.totalChanges })}</summary><ReleaseChanges changes={proposal.changes} unlisted={Math.max(0, proposal.totalChanges - proposal.changes.length)} /></details>}
      {preview.commands.length > 0 && (
        <details className="ask-confirm-details">
          <summary>{t('{count, plural, one {# command it runs} other {# commands it runs}}', { count: preview.commands.length })}</summary>
          <dl className="approval-facts">{preview.commands.map((command, index) => <div key={index}><dt>{commandLabel(t, command.label)}</dt><dd><code className="release-command">{command.command}</code></dd></div>)}</dl>
        </details>
      )}
    </div>
  );
}
