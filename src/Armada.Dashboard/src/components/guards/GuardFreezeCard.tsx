import { useCallback, useEffect, useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateGuardEvents, getFreeze, settleFreeze } from 'armada-ai-client';
import type { FreezeDetail, FreezeReleaseRequest, GuardEvent, GuardName, InboxItem } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { inboxItemDetail } from '../../lib/deploymentApprovalLabel';
import { FREEZE_SCOPE_TEXT, freezeSubjectHref } from '../../lib/freezes';
import { GUARD_HELP_TEXT, GUARD_LIMITS_PATH, guardTripText, inboxTrip } from '../../lib/guards';
import { INBOX_KINDS } from '../../lib/inboxKinds';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import ApprovalFacts, { type ApprovalFact } from '../approvals/ApprovalFacts';
import ApprovalFrame from '../approvals/ApprovalFrame';
import SnoozeButton from '../approvals/SnoozeButton';
import FreezeWorkList from '../freezes/FreezeWorkList';
import ConfirmDialog from '../shared/ConfirmDialog';
import DialogShell from '../shared/DialogShell';
import GuardChain from './GuardChain';

/** Work that a limit stopped: what happened in one sentence, what it holds, what led to it, and the ways to go on. */
export default function GuardFreezeCard({ item, highlighted, onChanged }: { item: InboxItem; highlighted?: boolean; onChanged: () => void }) {
  const { t, formatRelativeTime, locale } = useLocale();
  const id = useId();
  const freezeId = item.entityId!;
  const [detail, setDetail] = useState<FreezeDetail | null>(null);
  const [trip, setTrip] = useState<GuardEvent | null>(null);
  const [raising, setRaising] = useState(false);
  const [closing, setClosing] = useState(false);
  const [limit, setLimit] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [done, setDone] = useState('');
  const employeeName = useEmployeeNames([detail?.freeze.scope === 'Lineage' ? null : detail?.freeze.scopeId, item.employeeId]);

  const read = useCallback(async () => {
    // The card says what it can without these: they add what is held and what led to it.
    const [held, trips] = await Promise.all([getFreeze(freezeId).catch(() => null), enumerateGuardEvents({ freezeId, maxResults: 1 }).catch(() => null)]);
    setDetail(held);
    setTrip(trips?.objects[0] ?? null);
  }, [freezeId]);
  useEffect(() => { void read(); }, [read]);

  const counted = trip ?? inboxTrip(item);
  const guard: GuardName | null = counted?.guard ?? detail?.freeze.guard ?? null;
  const renewal = item.kind === INBOX_KINDS.lineageRenewal;
  const format = (value: number) => value.toLocaleString(locale);
  const sentence = counted ? guardTripText(t, counted, format) : inboxItemDetail(t, item);
  const can = (option: string) => item.options?.includes(option) ?? option === 'release';
  const subject = detail ? freezeSubjectHref(detail.freeze) : item.lineageId ? `/lineages/${encodeURIComponent(item.lineageId)}` : null;

  async function settle(request: FreezeReleaseRequest, said: string) {
    setBusy(true);
    setError('');
    try {
      await settleFreeze(freezeId, request);
      setRaising(false);
      setClosing(false);
      setDone(said);
      onChanged();
    } catch (err: unknown) {
      setClosing(false);
      setError(apiErrorMessage(err, t('The answer was not saved. Try again.')));
    } finally {
      setBusy(false);
    }
  }

  const facts: ApprovalFact[] = [];
  if (detail) facts.push({ key: 'what', label: t('What is frozen'), value: <>{t(FREEZE_SCOPE_TEXT[detail.freeze.scope])}{subject && <> · <Link to={subject}>{employeeName(detail.freeze.scopeId) ?? detail.freeze.subjectTitle ?? t('Open it')}</Link></>}</> });
  else if (subject) facts.push({ key: 'what', label: t('What is frozen'), value: <Link to={subject}>{t('Everything this piece of work caused')}</Link> });
  if (detail) facts.push({ key: 'held', label: t('What waits'), value: detail.work.heldCount + detail.work.runningCount === 0 ? t('Nothing yet. New work has to wait.') : t('{{held}} waiting, {{running}} running', { held: detail.work.heldCount, running: detail.work.runningCount }) });
  if (guard) facts.push({ key: 'why', label: t('What the limit is for'), value: <>{t(GUARD_HELP_TEXT[guard])} <Link to={GUARD_LIMITS_PATH}>{t('See all limits')}</Link></> });
  if (detail) facts.push({ key: 'since', label: t('Since'), value: formatRelativeTime(detail.freeze.createdUtc) });

  const highest = Math.max(counted?.limit ?? 0, counted?.used ?? 0);
  const raiseReady = Number.isInteger(Number(limit)) && Number(limit) > highest;

  return (
    <ApprovalFrame id={`item-${freezeId}`} name={renewal ? t('Should this work go on?') : sentence} kind="guard" status={done ? 'allowed' : 'pending'} statusLabel={done ? t('Settled') : t('Waits for you')} pending={!done} highlighted={highlighted}>
      <p id={id} className="feedback-lead">{sentence}</p>
      <p className="feedback-text">{renewal ? t('Nothing went wrong. Work that runs this long needs a person to say that it should go on.') : t('Armada stopped it to be safe. Nothing more starts until you decide.')}</p>
      <ApprovalFacts facts={facts} />
      {detail && detail.work.heldCount + detail.work.runningCount > 0 && <details className="ask-confirm-details"><summary>{t('See the work')}</summary><FreezeWorkList work={detail.work} /></details>}
      {trip && trip.chain.length > 0 && <details className="ask-confirm-details"><summary>{t('What led to it')}</summary><GuardChain acts={trip.chain} /></details>}
      {error && !raising && <div className="alert alert-error" role="alert">{error}</div>}
      {done ? <p role="status">{done}</p> : (
        <div className="cli-perm-actions">
          <button type="button" className="btn btn-sm btn-primary" disabled={busy} aria-describedby={id} onClick={() => void settle({ action: 'Release' }, t('It goes on.'))} title={t('The work that waits starts again, and may use as much again before it is stopped.')}>{busy && !raising && !closing ? t('Working...') : t('Let it go on')}</button>
          {can('raise_limit') && <button type="button" className="btn btn-sm" disabled={busy} aria-describedby={id} onClick={() => { setError(''); setLimit(''); setRaising(true); }}>{t('Go on with a higher limit')}</button>}
          {can('close_lineage') && <button type="button" className="btn btn-sm btn-danger" disabled={busy} aria-describedby={id} onClick={() => setClosing(true)}>{t('End this work')}</button>}
          <SnoozeButton itemId={freezeId} describedBy={id} disabled={busy} onSnoozed={onChanged} />
        </div>
      )}
      <DialogShell open={raising} title={t('Go on with a higher limit')} subtitle={t('The new limit counts for this piece of work only.')} onClose={() => { if (!busy) setRaising(false); }} dismissible={!busy}
        footer={(
          <>
            <button type="button" className="btn" onClick={() => setRaising(false)} disabled={busy}>{t('Cancel')}</button>
            <button type="button" className="btn btn-primary" disabled={busy || !raiseReady} onClick={() => void settle({ action: 'Release', limit: Number(limit) }, t('It goes on.'))}>{busy ? t('Working...') : t('Go on')}</button>
          </>
        )}>
        <div className="dialog-stack">
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <p>{sentence}</p>
        <div className="form-group">
          <label htmlFor={`${id}-limit`}>{t('New limit (more than {{limit}})', { limit: format(highest) })}</label>
          <input id={`${id}-limit`} type="number" min={highest + 1} step={1} value={limit} onChange={(event) => setLimit(event.target.value)} />
        </div>
        </div>
      </DialogShell>
      <ConfirmDialog open={closing} title={t('End this work?')} message={t('What waits is cancelled, and nothing new can start from it. What is finished stays.')} confirmLabel={t('End this work')} cancelLabel={t('Keep it')} danger onCancel={() => setClosing(false)} onConfirm={() => void settle({ action: 'CloseLineage' }, t('The work has ended.'))} />
    </ApprovalFrame>
  );
}
