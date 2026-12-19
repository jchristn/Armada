import { useCallback, useEffect, useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApiError, apiErrorMessage, approveRelease, getReleaseApproval, getReleaseRun, rejectRelease } from 'armada-ai-client';
import type { ReleaseApproval, ReleaseRun } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { isOutOfDate } from '../../lib/answeredElsewhere';
import { REGISTRY_WITHDRAWAL_TEXT } from '../../lib/registries';
import { alternativeText, APPROVAL_STATE_BADGE, approvalParts, releaseHref, VERSION_BUMP_TEXT, versionError } from '../../lib/releases';
import { useEmployeeName } from '../../lib/useEmployeeNames';
import { useRegistries } from '../../lib/useRegistries';
import { useUserNames } from '../../lib/useUserNames';
import EmployeeRef from '../employees/EmployeeRef';
import { PackageTargets, PermanenceNote, ReleaseChanges } from '../releases/ReleaseParts';
import DialogShell from '../shared/DialogShell';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import ApprovalFacts, { type ApprovalFact } from './ApprovalFacts';
import ApprovalFrame from './ApprovalFrame';
import SnoozeButton from './SnoozeButton';

interface ReleaseApprovalCardProps {
  approvalId: string;
  /** Name of the vessel, from the page or the inbox item around it. */
  vesselName?: string | null;
  /** Link to the release, where the card stands outside its page. */
  showRelease?: boolean;
  onAnswered?: () => void;
  /** More landed, so the question was asked again and this card is out of date. Without it, onAnswered is called. */
  onMoved?: () => void;
  onSnoozed?: () => void;
}

const OWN = 'own';

/** A person picks the number of a release, or decides about taking one back. It says what cannot be undone beside the answer. */
export default function ReleaseApprovalCard({ approvalId, vesselName, showRelease, onAnswered, onMoved, onSnoozed }: ReleaseApprovalCardProps) {
  const { t, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const id = useId();
  const userName = useUserNames();
  const registries = useRegistries();
  const [approval, setApproval] = useState<ReleaseApproval | null>(null);
  const [run, setRun] = useState<ReleaseRun | null>(null);
  const [readError, setReadError] = useState('');
  const [choice, setChoice] = useState('');
  const [own, setOwn] = useState('');
  const [understood, setUnderstood] = useState(false);
  const [rejecting, setRejecting] = useState(false);
  const [comment, setComment] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const asker = useEmployeeName(approval?.requestedByEmployeeId);

  const read = useCallback(async () => {
    try {
      const found = await getReleaseApproval(approvalId);
      setApproval(found);
      setChoice((current) => current || found.proposedVersion || OWN);
      setReadError('');
      getReleaseRun(found.releaseId).then(setRun).catch(() => setRun(null));
    } catch (err: unknown) {
      setReadError(apiErrorMessage(err, t('The question could not be read.')));
    }
  }, [approvalId, t]);
  useEffect(() => { void read(); }, [read]);

  if (!approval) return readError ? <ErrorState message={readError} onRetry={() => void read()} /> : <LoadingState />;
  const withdrawal = approval.kind === 'Withdrawal';
  const lost = approval.kind === 'LostPush';
  const asksVersion = !withdrawal && !lost;
  const parts = approvalParts(approval);
  const open = approval.state === 'Open';
  const name = vesselName || approval.releaseId;
  const version = !asksVersion ? approval.currentVersion ?? '' : choice === OWN ? own.trim() : choice;
  const summary = lost ? t('Was the push of {{vessel}} {{version}} lost?', { vessel: name, version }) : withdrawal ? t('Take back {{vessel}} {{version}}?', { vessel: name, version }) : t('Release {{vessel}} as {{version}}?', { vessel: name, version: version || '...' });
  const versionProblem = !asksVersion ? null : version ? versionError(version) : 'Type a version such as 1.4.0 or 2.0.0-rc.1.';
  const rehearsal = !!run?.dryRun;
  const mustConfirm = asksVersion && approval.firstRelease && !rehearsal;
  const alternatives = parts.alternatives.some((line) => line.label === approval.proposedVersion) || !approval.proposedVersion ? parts.alternatives
    : [{ approvalId: approval.id, ordinal: -1, kind: 'Alternative' as const, label: approval.proposedVersion, detail: approval.reason, reference: null }, ...parts.alternatives];

  async function answer(act: () => Promise<ReleaseApproval>) {
    try {
      setBusy(true);
      setError('');
      const closed = await act();
      setApproval({ ...closed, lines: closed.lines.length > 0 ? closed.lines : approval!.lines });
      setRejecting(false);
      onAnswered?.();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The answer was not saved. Try again.')));
      // More landed, or somebody else was faster: show how it stands now. The new question has its own card.
      if (err instanceof ApiError && err.status === 409) {
        setRejecting(false);
        void read();
        // This card can give way to the new one at once, so the words stand apart from it.
        if (isOutOfDate(err)) { pushToast('warning', t('More changes landed, so this question is out of date. Nothing was released. Read the new question.')); (onMoved ?? onAnswered)?.(); }
        else onAnswered?.();
      }
    } finally {
      setBusy(false);
    }
  }

  const facts: ApprovalFact[] = [];
  if (approval.requestedByEmployeeId) facts.push({ key: 'asker', label: t('Asked by'), value: <EmployeeRef name={asker ?? approval.requestedByEmployeeId} id={approval.requestedByEmployeeId} /> });
  if (asksVersion) facts.push({ key: 'now', label: t('Released last'), value: approval.currentVersion ?? t('Nothing yet. This is the first release.') });
  if (approval.reason) facts.push({ key: 'why', label: asksVersion ? t('Why this number') : t('Why'), value: approval.reason });
  facts.push({
    key: 'where', label: lost ? t('Where it may be published') : withdrawal ? t('What happens') : t('Where it goes'),
    value: withdrawal ? (
      <ul className="plain-list">{parts.packages.map((line) => {
        const kind = registries?.find((registry) => registry.id === line.reference)?.kind;
        return <li key={`${line.reference}:${line.label}`}><code>{line.label}</code>: {kind ? t(REGISTRY_WITHDRAWAL_TEXT[kind]) : line.detail}</li>;
      })}</ul>
    ) : <PackageTargets packages={parts.packages} registries={registries} />,
  });
  if (parts.files.length > 0) facts.push({ key: 'files', label: t('Files that change'), value: <code>{parts.files.map((line) => line.label).join(', ')}</code> });
  if (approval.commitHash) facts.push({ key: 'commit', label: t('Commit'), value: <><code>{approval.commitHash.slice(0, 12)}</code> {asksVersion && <span className="text-dim">{t('Your answer is for this commit. When more lands before it starts, you are asked again.')}</span>}</> });
  if (showRelease) facts.push({ key: 'release', label: t('Release'), value: <Link to={`${releaseHref(approval.releaseId)}?approval=${encodeURIComponent(approval.id)}`}>{t('Open the release')}</Link> });
  const badge = APPROVAL_STATE_BADGE[approval.state];
  const changes = [...parts.breaking, ...parts.features, ...parts.fixes, ...parts.others].map((line) => ({ kind: line.kind, subject: line.label, commitHash: line.reference ?? '' }));

  return (
    <ApprovalFrame name={summary} label={lost ? t('Lost push to decide') : withdrawal ? t('Withdrawal to approve') : t('Release to approve')} status={open ? 'pending' : approval.state === 'Approved' ? 'executed' : approval.state === 'Rejected' ? 'rejected' : 'stale'} statusLabel={t(badge.text)} pending={open}>
      <div className="release-approval">
      <p id={`${id}-summary`} className="ask-confirm-summary release-approval-title">{summary}</p>
      {rehearsal && <p className="alert alert-info" role="note">{t('This is a dry run. It builds and checks, publishes nothing and makes no tag.')}</p>}
      {approval.state === 'Stale' && <p className="alert alert-info" role="note">{t('More changes landed, so this question is out of date. The new one waits beside it.')}</p>}
      <ApprovalFacts facts={facts} />
      {asksVersion && open && (
        <fieldset className="form-fieldset release-versions" disabled={busy}>
          <legend>{t('Which version')}</legend>
          {alternatives.map((line) => (
            <label key={line.label} className="checkbox-row">
              <input type="radio" name={`${id}-version`} checked={choice === line.label} onChange={() => setChoice(line.label)} />
              <span><strong>{line.label}</strong> {line.label === approval.proposedVersion && <span className="tag">{t('Proposed')}</span>} {line.reference && approval.currentVersion && <span className="tag">{t(VERSION_BUMP_TEXT[line.reference as keyof typeof VERSION_BUMP_TEXT] ?? line.reference)}</span>} {line.reference && <span className="text-dim">{alternativeText(t, line, approval.currentVersion)}</span>}</span>
            </label>
          ))}
          <label className="checkbox-row"><input type="radio" name={`${id}-version`} checked={choice === OWN} onChange={() => setChoice(OWN)} /> <span>{t('Another one')}</span></label>
          {choice === OWN && <input type="text" className="mono" aria-label={t('Version')} value={own} placeholder="1.4.0" onChange={(event) => setOwn(event.target.value)} aria-invalid={!!own && !!versionProblem} spellCheck={false} />}
          {choice === OWN && own && versionProblem && <span className="form-error">{t(versionProblem)}</span>}
        </fieldset>
      )}
      {asksVersion && (
        <details className="ask-confirm-details" open={open && (parts.breaking.length > 0 || changes.length <= 12)}>
          <summary>{t(approval.currentVersion ? '{count, plural, one {# change since the last release} other {# changes since the last release}}' : '{count, plural, one {# change in this first release} other {# changes in this first release}}', { count: changes.length + parts.unlisted })}{parts.breaking.length > 0 && ` (${t('{count, plural, one {# breaks callers} other {# break callers}}', { count: parts.breaking.length })})`}</summary>
          <ReleaseChanges changes={changes} unlisted={parts.unlisted} />
        </details>
      )}
      {open && withdrawal && <div className="alert alert-warning release-permanence" role="note"><strong>{t('What cannot be undone')}</strong> <p>{t('It hides the version from new installs. Whoever has it keeps it, and at most registries the number cannot be used again.')}</p></div>}
      {open && lost && <div className="alert alert-warning release-permanence" role="note">{t('The release ends as failed. The version may be published, so Armada does not push it again. If the Harbor comes back, Armada corrects the record and pushes nothing.')}</div>}
      {open && lost && <label className="form-field"><span>{t('Why the push is lost')}</span><textarea rows={2} value={comment} onChange={(event) => setComment(event.target.value)} disabled={busy} /></label>}
      {open && asksVersion && !rehearsal && <PermanenceNote registries={registries} packages={parts.packages} firstRelease={approval.firstRelease} fallback={approval.permanenceNote} />}
      {open && mustConfirm && <label className="checkbox-row"><input type="checkbox" checked={understood} onChange={(event) => setUnderstood(event.target.checked)} disabled={busy} /> <span>{t('I have read what this release does and what cannot be undone.')}</span></label>}
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {open && (
        <div className="cli-perm-actions">
          <button type="button" className={`btn btn-sm ${asksVersion ? 'btn-primary' : 'btn-danger'}`} aria-describedby={`${id}-summary`} disabled={busy || !!versionProblem || (mustConfirm && !understood) || (lost && !comment.trim())}
            onClick={() => void answer(() => approveRelease(approval.id, lost ? { comment: comment.trim() } : withdrawal ? {} : { version }))}
            title={!asksVersion ? undefined : rehearsal ? t('The dry run goes on with this number.') : t('Armada builds this version, another employee checks it, and then it is published. Nobody asks you again.')}>
            {busy && !rejecting ? t('Working...') : lost ? t('Declare the push lost') : withdrawal ? t('Take it back') : rehearsal ? t('Go on with {{version}}', { version: version || '...' }) : t('Approve {{version}} and publish', { version: version || '...' })}
          </button>
          {!lost && <button type="button" className="btn btn-sm" aria-describedby={`${id}-summary`} disabled={busy} onClick={() => setRejecting(true)}>{withdrawal ? t('Leave it published') : t('Do not release')}</button>}
          <SnoozeButton itemId={approval.id} describedBy={`${id}-summary`} disabled={busy} onSnoozed={onSnoozed ? () => onSnoozed() : undefined} />
        </div>
      )}
      {!open && approval.answeredUtc && <p className="ask-confirm-outcome text-dim">{[approval.approvedVersion && t('Version {{version}}', { version: approval.approvedVersion }), userName(approval.answeredByUserId) ?? approval.answeredByUserId, formatDateTime(approval.answeredUtc), approval.comment].filter(Boolean).join(', ')}</p>}
      <DialogShell open={rejecting} title={withdrawal ? t('Leave it published?') : t('Do not release this?')} subtitle={withdrawal ? t('The version stays where it is.') : t('The release ends and nothing is published. You can start another one later.')} onClose={() => setRejecting(false)} dismissible={!busy}
        footer={<><button type="button" className="btn" onClick={() => setRejecting(false)} disabled={busy}>{t('Cancel')}</button><button type="button" className="btn btn-danger" disabled={busy} onClick={() => void answer(() => rejectRelease(approval.id, { comment: comment.trim() || null }))}>{busy ? t('Working...') : withdrawal ? t('Leave it published') : t('End the release')}</button></>}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <label className="form-field"><span>{t('Reason (optional)')}</span><textarea rows={3} value={comment} onChange={(event) => setComment(event.target.value)} /></label>
      </DialogShell>
      </div>
    </ApprovalFrame>
  );
}
