import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { abandonPublishIntent, ApiError, apiErrorMessage, cancelRelease, getReleaseRun, getReleaseWorkflow, listPublishIntents, retryRelease, withdrawRelease } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Release, ReleaseRun, ReleaseWorkflow, PublishIntent } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { registryHref } from '../../lib/registries';
import {
  canWithdraw, conditionFix, conditionText, packagePageUrl, PUBLISH_INTENT_BADGE, RELEASE_RUN_BADGE, RELEASE_STAGE_TEXT, releaseActions, releaseVersionOf, STAGE_STANDING_TEXT, stageStandings, WORKFLOW_STATE_BADGE,
} from '../../lib/releases';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { lostPushCard } from '../../lib/lostPush';
import { useRegistries } from '../../lib/useRegistries';
import { useUserNames } from '../../lib/useUserNames';
import ApprovalFacts, { type ApprovalFact } from '../approvals/ApprovalFacts';
import ReleaseApprovalCard from '../approvals/ReleaseApprovalCard';
import EmployeeRef from '../employees/EmployeeRef';
import ConfirmDialog from '../shared/ConfirmDialog';
import CopyButton from '../shared/CopyButton';
import DialogShell from '../shared/DialogShell';
import { ErrorState } from '../shared/StateBlocks';
import WordBadge from '../shared/WordBadge';
import ReleasePropagations from './ReleasePropagations';
import ReleaseRecord from './ReleaseRecord';
import '../artifacts/Artifacts.css';
import './Releases.css';

interface ReleasePipelineProps {
  release: Release;
  vesselName?: string | null;
  /** A card that a link asks for; without it the one the release waits for is shown. */
  approvalId?: string | null;
  propagationId?: string | null;
}

type Asked = 'retry' | 'accept' | 'cancel' | null;

/** Where a release stands: its stages, the approved version, what was built with its hashes, and the page of each package at its registry. */
export default function ReleasePipeline({ release, vesselName, approvalId, propagationId }: ReleasePipelineProps) {
  const { t, formatDateTime } = useLocale();
  const { user, isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const registries = useRegistries();
  const userName = useUserNames();
  const [run, setRun] = useState<ReleaseRun | null>(null);
  const [intents, setIntents] = useState<PublishIntent[]>([]);
  const [workflow, setWorkflow] = useState<ReleaseWorkflow | null>(null);
  const [error, setError] = useState('');
  const [actError, setActError] = useState('');
  const [asked, setAsked] = useState<Asked>(null);
  const [withdrawing, setWithdrawing] = useState(false);
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [proposedCard, setProposedCard] = useState<string | null>(null);
  const [lostCard, setLostCard] = useState<string | null>(null);
  const [freeing, setFreeing] = useState<PublishIntent | null>(null);
  const employeeName = useEmployeeNames([run?.employeeId ?? null, run?.verifierEmployeeId ?? null]);

  const load = useCallback(async () => {
    const orNone = <T,>(read: Promise<T>) => read.catch((err: unknown) => { if (err instanceof ApiError && err.status === 404) return null; throw err; });
    try {
      const [found, claims] = await Promise.all([orNone(getReleaseRun(release.id)), listAll((page) => listPublishIntents(page, release.id))]);
      // A release is published by an employee or by a workflow, never by both.
      const started = found ? null : await orNone(getReleaseWorkflow(release.id));
      setRun(found);
      setLostCard(await lostPushCard(found));
      setIntents(claims.objects);
      setWorkflow(started);
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The state of this release could not be read.')));
    }
  }, [release.id, t]);
  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['release.', 'publish.', 'propagation.'], () => void load());

  async function act(call: () => Promise<unknown>, done: string) {
    try {
      setBusy(true);
      setActError('');
      await call();
      pushToast('success', done);
      setWithdrawing(false);
      setAsked(null);
      setFreeing(null);
    } catch (err: unknown) {
      setActError(apiErrorMessage(err, t('That did not work.')));
      setAsked(null);
      setFreeing(null);
    } finally {
      setBusy(false);
      void load();
    }
  }

  const mayManage = isAdmin || isTenantAdmin || (!!run?.userId && run.userId === user?.user?.id);
  const registry = (id: string | null | undefined) => registries?.find((entry) => entry.id === id) ?? null;
  // A release that was written down by hand has no pipeline. Its record and its updates can still say something.
  // The card the release waits for comes first: a link, or a version proposed here, can name one that is settled.
  const cardId = (run?.stage === 'ApproveVersion' ? run.approvalId : null) ?? proposedCard ?? lostCard ?? approvalId;
  const actions = run ? releaseActions(run) : null;
  const version = releaseVersionOf(run, release);
  const facts: ApprovalFact[] = [];
  if (run) {
    facts.push({ key: 'state', label: t('State'), value: <><WordBadge badge={RELEASE_RUN_BADGE[run.state]} />{run.dryRun && <> <span className="tag">{t('Dry run')}</span></>}</> });
    facts.push({ key: 'version', label: t('Approved version'), value: run.approvedVersion ? <><strong>{run.approvedVersion}</strong> {run.approvedByUserId && <span className="text-dim">{t('by {{name}}', { name: userName(run.approvedByUserId) ?? run.approvedByUserId })}</span>}</> : run.proposedVersion ? t('None yet. {{version}} is proposed.', { version: run.proposedVersion }) : t('None yet.') });
    if (run.employeeId) facts.push({ key: 'employee', label: t('Prepares and publishes'), value: <EmployeeRef name={employeeName(run.employeeId) ?? run.employeeId} id={run.employeeId} /> });
    if (run.verifierEmployeeId) facts.push({ key: 'verifier', label: t('Checks it'), value: <EmployeeRef name={employeeName(run.verifierEmployeeId) ?? run.verifierEmployeeId} id={run.verifierEmployeeId} /> });
    if (run.releaseCommit ?? run.baseCommit) facts.push({ key: 'commit', label: t('Commit'), value: <><code className="release-hash">{run.releaseCommit ?? run.baseCommit}</code> <CopyButton text={(run.releaseCommit ?? run.baseCommit) as string} /></> });
    const missions = [['Prepare', run.prepareMissionId], ['Verify', run.verifyMissionId], ['Publish', run.publishMissionId]].filter(([, id]) => id) as [keyof typeof RELEASE_STAGE_TEXT, string][];
    if (missions.length > 0) facts.push({ key: 'missions', label: t('Missions'), value: missions.map(([stage, id], index) => <span key={stage}>{index > 0 && ', '}<Link to={`/missions/${encodeURIComponent(id)}`}>{t(RELEASE_STAGE_TEXT[stage].name)}</Link></span>) });
  }
  const standings = run ? stageStandings(run) : [];
  const blocked = run?.blockedCondition ? { condition: run.blockedCondition, registryId: run.publishRegistryId, holds: false } : null;
  const fix = run && blocked ? conditionFix(blocked, { vesselId: run.vesselId, employeeId: run.employeeId, secretId: registry(run.publishRegistryId)?.secretId }) : null;
  const closeAsk = () => { if (!busy) setAsked(null); };

  return (
    <>
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {cardId && <div className="artifact-card"><ReleaseApprovalCard key={cardId} approvalId={cardId} vesselName={vesselName} onAnswered={() => void load()} /></div>}
      {run && (
        <section className="card artifact-card" aria-labelledby="release-pipeline">
          <div className="authority-sections-head">
            <h3 id="release-pipeline">{t('Pipeline')}</h3>
            {mayManage && actions && (
              <span className="row-actions">
                {actions.retry && <button type="button" className="btn btn-sm btn-primary" disabled={busy} onClick={() => setAsked('retry')}>{t('Try again')}</button>}
                {actions.accept && <button type="button" className="btn btn-sm" disabled={busy} onClick={() => setAsked('accept')}>{t('Go on as it is')}</button>}
                {canWithdraw(run, intents) && <button type="button" className="btn btn-sm btn-danger" disabled={busy} onClick={() => { setReason(''); setActError(''); setWithdrawing(true); }}>{t('Take it back')}</button>}
                {actions.cancel && <button type="button" className="btn btn-sm" disabled={busy} onClick={() => setAsked('cancel')}>{t('End the release')}</button>}
              </span>
            )}
          </div>
          <ol className="release-stages" aria-label={t('Stages')}>
            {standings.map(({ stage, standing }) => (
              <li key={stage} className={`is-${standing}`} aria-current={standing === 'now' ? 'step' : undefined} title={t(RELEASE_STAGE_TEXT[stage].detail)}><strong>{t(RELEASE_STAGE_TEXT[stage].name)}</strong><span className="text-dim">{t(STAGE_STANDING_TEXT[standing])}</span></li>
            ))}
          </ol>
          {actError && !withdrawing && <div className="alert alert-error" role="alert">{actError}</div>}
          {run.message && (run.state === 'Failed' || run.state === 'WaitingForPerson') && run.stage !== 'ApproveVersion' && (
            <div className={`alert ${run.state === 'Failed' ? 'alert-error' : 'alert-warning'}`}>{blocked && <strong>{conditionText(t, blocked, registry(run.publishRegistryId)?.name ?? '')} </strong>}{run.message} {fix && <Link to={fix.href}>{t(fix.label)}</Link>}</div>
          )}
          <ApprovalFacts facts={facts} />
          {run.packages.length > 0 && (
            <>
              <h4>{t('What was built')}</h4>
              <div className="table-wrap"><table>
                <thead><tr><th scope="col">{t('File')}</th><th scope="col">{t('Registry')}</th><th scope="col">{t('Published')}</th><th scope="col">{t('Checked')}</th></tr></thead>
                <tbody>{run.packages.map((entry) => {
                  const target = registry(entry.registryId);
                  const intent = intents.find((claim) => claim.id === entry.publishIntentId);
                  const page = intent?.state === 'Confirmed' ? packagePageUrl(target, entry.package, version) : null;
                  return (
                    <tr key={`${entry.registryId}:${entry.fileName}`}>
                      <td><code>{entry.fileName}</code>{entry.sha256 && <div className="release-hash text-dim"><code title={t('SHA-256 of the file')}>sha256:{entry.sha256}</code> <CopyButton text={entry.sha256} /></div>}</td>
                      <td><Link to={registryHref(entry.registryId)}>{target?.name ?? entry.registryId}</Link><div className="text-dim">{entry.package}</div></td>
                      <td>{intent ? <WordBadge badge={PUBLISH_INTENT_BADGE[intent.state]} /> : <span className="text-dim">{t('Not yet')}</span>}{page && <div><a href={page} target="_blank" rel="noreferrer">{t('See it at the registry')}</a></div>}</td>
                      <td>{entry.verified ? t('Yes') : t('Not yet')}</td>
                    </tr>
                  );
                })}</tbody>
              </table></div>
            </>
          )}
          {mayManage && run.state !== 'Running' && intents.filter((claim) => claim.state === 'Intent' && !claim.mayHavePushed).map((claim) => (
            <p key={claim.id} className="text-dim">{t('This release still holds {{package}} {{version}}, which it never pushed.', { package: claim.package, version: claim.version })} <button type="button" className="btn btn-sm" disabled={busy} onClick={() => setFreeing(claim)}>{t('Free the version')}</button></p>
          ))}
        </section>
      )}
      {workflow && (
        <section className="card artifact-card" aria-labelledby="release-workflow">
          <h3 id="release-workflow">{t('Workflow that publishes it')}</h3>
          <ApprovalFacts facts={[
            { key: 'state', label: t('State'), value: <><WordBadge badge={WORKFLOW_STATE_BADGE[workflow.state]} /> {workflow.message && <span className="text-dim">{workflow.message}</span>}</> },
            { key: 'what', label: t('Workflow'), value: <><code>{workflow.workflow ?? workflow.tagName}</code> {workflow.runUrl && <a href={workflow.runUrl} target="_blank" rel="noreferrer">{t('Open it at GitHub')}</a>}</> },
            { key: 'version', label: t('Version'), value: <>{workflow.version} <code className="text-dim">{workflow.commit.slice(0, 12)}</code></> },
            { key: 'started', label: t('Started'), value: formatDateTime(workflow.createdUtc) },
          ]} />
        </section>
      )}
      <ReleasePropagations release={release} wantedId={propagationId} canOpen={isAdmin || isTenantAdmin} />
      {(run || workflow) && <ReleaseRecord releaseId={release.id} />}

      <ConfirmDialog open={asked === 'retry'} title={t('Try this stage again?')} message={t('Armada asks each registry first, so nothing is pushed a second time.')} confirmLabel={t('Try again')} onCancel={closeAsk} onConfirm={() => void act(() => retryRelease(release.id), t('The release goes on.'))} />
      <ConfirmDialog open={asked === 'accept'} title={t('Go on as it is?')} danger confirmLabel={t('Go on')} onCancel={closeAsk} onConfirm={() => void act(() => retryRelease(release.id, { accept: true }), t('The release goes on.'))}
        message={run?.stage === 'Publish' ? t('The registry holds something that Armada cannot tell apart from what was built. If you go on, Armada may publish over it. Look at the registry first.') : t('The check after publishing failed. If you go on, the version stays published although that check did not pass.')} />
      <ConfirmDialog open={asked === 'cancel'} title={t('End this release?')} danger confirmLabel={t('End the release')} onCancel={closeAsk} onConfirm={() => void act(() => cancelRelease(release.id), t('The release ended.'))}
        message={intents.some((claim) => claim.mayHavePushed || claim.state === 'Confirmed') ? t('What is published already stays published. Nothing more is done.') : t('Nothing was published. Nothing more is done.')} />
      <ConfirmDialog open={freeing !== null} title={t('Free the version?')} message={t('Another release can then use {{package}} {{version}}. Nothing was pushed under it.', { package: freeing?.package ?? '', version: freeing?.version ?? '' })} confirmLabel={t('Free the version')} onCancel={() => setFreeing(null)}
        onConfirm={() => { if (freeing) void act(() => abandonPublishIntent(freeing.id, { reason: 'A person gave it up in the dashboard.' }), t('The version is free.')); }} />
      <DialogShell open={withdrawing} title={t('Take {{version}} back?', { version })} subtitle={t('You see what that does at each registry and confirm it on the next card.')} onClose={() => setWithdrawing(false)} dismissible={!busy}
        footer={<><button type="button" className="btn" onClick={() => setWithdrawing(false)} disabled={busy}>{t('Cancel')}</button><button type="button" className="btn btn-primary" disabled={busy || !reason.trim()} onClick={() => void act(async () => setProposedCard((await withdrawRelease(release.id, { reason: reason.trim() })).id), t('Confirm it on the card above.'))}>{t('Continue')}</button></>}>
        {actError && <div className="alert alert-error" role="alert">{actError}</div>}
        <label className="form-field"><span>{t('Why')}</span><textarea rows={3} value={reason} onChange={(event) => setReason(event.target.value)} /></label>
      </DialogShell>
    </>
  );
}
