import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { apiErrorMessage, dismissInboxNotices, getInbox, getMissionBlackBox, getMissionBlackBoxBrief, getSnoozedInbox, retryMissionLanding } from 'armada-ai-client';
import { copyToClipboard } from '../components/shared/CopyButton';
import { blackBoxAskHref, blackBoxAskPrompt, blackBoxAskState, blackBoxErrorStatus } from '../lib/blackbox';
import type { InboxItem, InboxSeverity } from 'armada-ai-client/types/models';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { notificationRoute } from '../lib/routing';
import ErrorModal from '../components/shared/ErrorModal';
import LoadingIndicator from '../components/shared/LoadingIndicator';
import LoadingValue from '../components/shared/LoadingValue';
import RefreshButton from '../components/shared/RefreshButton';
import PageHeader from '../components/shared/PageHeader';
import AutoRefreshSelect from '../components/shared/AutoRefreshSelect';
import { useAutoRefresh } from '../lib/useAutoRefresh';
import { inboxItemDetail, inboxItemTitle } from '../lib/deploymentApprovalLabel';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { ErrorState } from '../components/shared/StateBlocks';
import { CLI_PERMISSION_EVENT_PREFIX } from '../lib/cliPermissions';
import { isCardItem, RequestCard } from '../components/approvals/PendingApprovals';
import CliPermissionCountdown from '../components/cliPermissions/CliPermissionCountdown';
import EmployeeRef from '../components/employees/EmployeeRef';
import KeyExpiryNote from '../components/registries/KeyExpiryNote';
import ModelAlertActions from '../components/ModelAlertActions';
import { DELIVERY_KIND_TEXT, DELIVERY_TIERS } from '../lib/deliveryPreferences';
import AnsweredItemNote from '../components/inbox/AnsweredItemNote';
import FeedbackItemCard, { isFeedbackItem } from '../components/inbox/FeedbackItemCard';
import AnsweredElsewhere from '../components/inbox/AnsweredElsewhere';
import { useAnsweredElsewhere } from '../components/inbox/useAnsweredElsewhere';
import InboxAnswers from '../components/inbox/InboxAnswers';
import InboxAside from '../components/inbox/InboxAside';
import InboxGroup, { AnswerAllButton, sharedAnswer } from '../components/inbox/InboxGroup';
import RefusedAnswers, { type Refusal } from '../components/inbox/RefusedAnswers';
import SnoozeButton from '../components/approvals/SnoozeButton';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import { inboxItemHref } from '../lib/conversationQuestions';
import { FEEDBACK_EVENT_PREFIXES } from '../lib/feedback';
import { APPROVAL_KINDS, INBOX_KINDS, inboxActionLabel, groupInbox, inboxItemKey, isDismissible, isDismissibleFailure, isNotice, splitInboxTiers } from '../lib/inboxKinds';


function severityColor(severity: InboxSeverity): string {
  if (severity === 'Critical') return 'var(--red)';
  if (severity === 'Warning') return 'var(--yellow)';
  return 'var(--text-dim)';
}

/** The retry of a landing has a button of its own here, with what it does in its tip. */
const RETRY = ['retry_landing'];

/** Unread alerts previewed under Recent alerts; the rest are in the notification panel. */
const RECENT_ALERT_LIMIT = 8;
/** Decisions shown at first. Each card reads its own request, so a long list opens in steps. */
const DECISION_STEP = 10;
// The most ids the server dismisses in one request (CollectionLimits.MaxPageSize).
const DISMISS_LIMIT = 1000;

export default function Inbox() {
  const navigate = useNavigate();
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { notifications, unreadCount, markRead, markAllRead, pushToast } = useNotifications();
  const [items, setItems] = useState<InboxItem[]>([]);
  // What the person put aside; it is not in the list and not in the counts.
  const [aside, setAside] = useState<InboxItem[]>([]);
  // Keys of the items picked to be handled together, or null outside of that mode.
  const [picked, setPicked] = useState<string[] | null>(null);
  const [limit, setLimit] = useState(DECISION_STEP);
  // The first load has finished; until then the counts are unknown (not 0). Refreshes keep the shown values.
  const [loaded, setLoaded] = useState(false);
  // A read that worked once. Without it an empty list means that nobody knows, not that nothing waits.
  const [known, setKnown] = useState(false);
  const [loadError, setLoadError] = useState('');
  // What an answer or a retry ran into. A refresh of the list leaves it: only the person closes it.
  const [error, setError] = useState('');

  // What an answer did not reach or could not carry out.
  const [refused, setRefused] = useState<Refusal[]>([]);
  const [retrying, setRetrying] = useState<string | null>(null);

  const { elsewhere, noteList, settledHere, dismiss: dismissElsewhere } = useAnsweredElsewhere();

  // A short preview of the newest unread alerts; the heading always says how many there are in total.
  const allUnreadAlerts = useMemo(() => notifications.filter((n) => !n.read), [notifications]);
  const unreadAlerts = useMemo(() => allUnreadAlerts.slice(0, RECENT_ALERT_LIMIT), [allUnreadAlerts]);

  async function load() {
    try {
      const result = await getInbox();
      setItems(result || []);
      noteList(result || []);
      setKnown(true);
      setLoadError('');
    } catch (err: unknown) {
      setLoadError(apiErrorMessage(err, t('Failed to load inbox.')));
    } finally {
      setLoaded(true);
    }
    getSnoozedInbox().then((list) => setAside(list ?? [])).catch(() => setAside([]));
  }

  useEffect(() => { load(); }, []);

  const { seconds: refreshSeconds, setSeconds: setRefreshSeconds } = useAutoRefresh('inbox', load);

  // A request appears or is answered elsewhere: reload so its card appears or disappears promptly.
  useLiveRefresh([CLI_PERMISSION_EVENT_PREFIX, 'proposal.', 'question.', 'wake.', 'guard.', 'freeze.', 'lineage.', 'release.', 'registry.', 'secret.', 'propagation.', ...FEEDBACK_EVENT_PREFIXES], () => { void load(); });

  // A number in a brief and the link of a push open one tier or one kind of what waits.
  const [params, setParams] = useSearchParams();
  const tier = DELIVERY_TIERS.find((entry) => entry.tier === params.get('tier')) ?? null;
  const kind = params.get('kind');
  const kindText = kind && Object.prototype.hasOwnProperty.call(DELIVERY_KIND_TEXT, kind) ? DELIVERY_KIND_TEXT[kind] : null;
  const listed = useMemo(() => items.filter((item) => (!tier || (item.tier ? item.tier === tier.tier : tier.kinds.includes(item.kind))) && (!kindText || item.kind === kind)), [items, tier, kind, kindText]);
  function showAll() {
    const next = new URLSearchParams(params);
    next.delete('tier');
    next.delete('kind');
    setParams(next, { replace: true });
  }
  const { decisions: approvals, problems: interventions, notices } = useMemo(() => splitInboxTiers(listed), [listed]);
  const entries = useMemo(() => groupInbox(approvals), [approvals]);
  // Every failure of Needs intervention that the server dismisses when it is named.
  const failures = useMemo(() => interventions.filter(isDismissibleFailure), [interventions]);
  const [confirmFailures, setConfirmFailures] = useState(false);
  const pickedItems = useMemo(() => listed.filter((item) => item.id && picked?.includes(item.id)), [listed, picked]);

  // A link from a notification or another page points at one item: bring it into view once, and mark it.
  const wanted = params.get('item');
  const wantedHere = !!wanted && items.some((item) => isWanted(item));
  function isWanted(item: InboxItem) { return !!wanted && (item.id === wanted || item.entityId === wanted); }
  useEffect(() => {
    if (wantedHere) document.getElementById(`item-${wanted}`)?.scrollIntoView?.({ block: 'center' });
  }, [wanted, wantedHere]);

  // The card that was answered goes away with the button that had the focus: go on at the top of what is left.
  const listRef = useRef<HTMLDivElement>(null);
  const selectable = listed.filter((item) => item.id && !isNotice(item));
  // An item that a link points at is shown, however far down it waits.
  const entriesShown = Math.max(limit, entries.findIndex((group) => group.some(isWanted)) + 1);
  async function acted(settled: InboxItem[]) {
    settledHere(settled);
    await load();
    window.setTimeout(() => {
      if (document.activeElement && document.activeElement !== document.body) return;
      listRef.current?.querySelector<HTMLElement>('[data-inbox-heading]')?.focus({ preventScroll: true });
    }, 0);
  }

  // Without items the server takes every notice, and nothing else. Named items go in parts of at most the server's limit.
  async function dismiss(chosen?: InboxItem[]) {
    let gone: InboxItem[] = [];
    try {
      const kept = new Set<string>();
      const parts = chosen ? Array.from({ length: Math.ceil(chosen.length / DISMISS_LIMIT) }, (_, i) => chosen.slice(i * DISMISS_LIMIT, (i + 1) * DISMISS_LIMIT)) : [undefined];
      for (const part of parts) {
        const result = await dismissInboxNotices({ ids: part?.map((item) => item.id as string) });
        const keptHere = new Set(result?.kept ?? []);
        keptHere.forEach((id) => kept.add(id));
        gone = gone.concat((part ?? notices).filter((item) => !keptHere.has(item.id as string)));
      }
      if (kept.size > 0) {
        const titles = items.filter((item) => item.id && kept.has(item.id)).map((item) => inboxItemTitle(t, item));
        setError(t('The server did not dismiss: {{titles}}', { titles: (titles.length > 0 ? titles : [...kept]).join(', ') }));
      }
    } catch (err: unknown) {
      setError(apiErrorMessage(err, chosen
        ? t('The server did not dismiss: {{titles}}', { titles: chosen.map((item) => inboxItemTitle(t, item)).join(', ') })
        : t('The notices were not dismissed.')));
    }
    await acted(gone);
  }

  // A failed landing (often the host blocking it: a dirty checkout, a held lock) is fixed outside Armada and then
  // retried, so the inbox offers the retry directly.
  async function retryLanding(missionId: string) {
    setRetrying(missionId);
    try {
      await retryMissionLanding(missionId);
      pushToast('success', t('Landing succeeded! Mission status updated.'));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Landing failed.')));
    }
    await load();
    setRetrying(null);
  }

  // Failed missions have a black box entry: copy its brief as Markdown for a coding agent, copy the entry as JSON, or ask Armada about it.
  async function copyFixThis(missionId: string) {
    try {
      const brief = await getMissionBlackBoxBrief(missionId);
      await copyToClipboard(brief);
      pushToast('success', t('Black box Markdown copied. Paste it into your coding agent.'));
    } catch (err: unknown) {
      pushToast('error', blackBoxErrorStatus(err) === 404
        ? t('This mission has no black box entry yet.')
        : t('The brief could not be copied: {{message}}', { message: err instanceof Error ? err.message : String(err) }));
    }
  }

  async function copyJson(missionId: string) {
    try {
      const entry = await getMissionBlackBox(missionId);
      await copyToClipboard(JSON.stringify(entry, null, 2));
      pushToast('success', t('Black box JSON copied.'));
    } catch (err: unknown) {
      pushToast('error', blackBoxErrorStatus(err) === 404
        ? t('This mission has no black box entry yet.')
        : t('The JSON could not be copied: {{message}}', { message: err instanceof Error ? err.message : String(err) }));
    }
  }

  function askAboutFailure(missionId: string) {
    const prompt = blackBoxAskPrompt(missionId);
    navigate(blackBoxAskHref(prompt), { state: blackBoxAskState(prompt) });
  }

  function renderItem(item: InboxItem, i: number) {
    return (
      <div
        key={inboxItemKey(item, i)}
        id={isWanted(item) ? `item-${wanted}` : undefined}
        className="card clickable"
        style={{ padding: '0.75rem 1rem', borderInlineStart: `3px solid ${severityColor(item.severity)}`, cursor: 'pointer' }}
        onClick={() => navigate(inboxItemHref(item))}
        title={t('Click to open the page where you can act on this item.')}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '1rem', flexWrap: 'wrap' }}>
          <div style={{ minWidth: 0, flex: '1 1 240px' }}>
            <strong><Link className="inbox-title-link" to={inboxItemHref(item)} onClick={(e) => e.stopPropagation()}>{inboxItemTitle(t, item)}</Link></strong>
            {item.waitingSinceUtc && <span className="text-dim inbox-since" title={formatDateTime(item.waitingSinceUtc)}> {formatRelativeTime(item.waitingSinceUtc)}</span>}
            {item.kind === INBOX_KINDS.landingFailed ? (
              <pre className="text-dim inbox-failure-reason" style={{ margin: '0.2rem 0 0', whiteSpace: 'pre-wrap', wordBreak: 'break-word', fontFamily: 'monospace', fontSize: '0.85em' }}>{inboxItemDetail(t, item)}</pre>
            ) : (
              <div className="text-dim" style={{ marginTop: '0.2rem' }}>{inboxItemDetail(t, item)}</div>
            )}
            {item.entityType === 'mission' && (item.vesselName || item.employeeName) && (
              <div className="inbox-work-of" style={{ marginTop: '0.2rem', fontSize: '0.8rem' }} onClick={(e) => e.stopPropagation()}>
                {item.vesselName && <><span className="text-dim">{t('Vessel')}</span>{' '}{item.vesselId ? <Link to={`/vessels/${item.vesselId}`}>{item.vesselName}</Link> : item.vesselName}</>}
                {item.vesselName && item.employeeName && <span className="text-dim"> · </span>}
                {item.employeeName && <><span className="text-dim">{t('Employee')}</span>{' '}<EmployeeRef name={item.employeeName} id={item.employeeId} /></>}
              </div>
            )}
            {item.registryKey && !item.registryKey.chatConnectionId && <KeyExpiryNote status={item.registryKey} />}
            {item.kind === INBOX_KINDS.modelAlert && item.modelAlert?.employeeName && (
              <div style={{ marginTop: '0.2rem' }}>
                <span className="text-dim">{t('Employee')}</span>{' '}
                <EmployeeRef name={item.modelAlert.employeeName} id={item.modelAlert.employeeId} duty={item.modelAlert.duty} />
              </div>
            )}
            {item.kind === INBOX_KINDS.modelAlert && item.modelAlert && (
              <ModelAlertActions alert={item.modelAlert} onApplied={(result) => {
                if (result?.record?.result) pushToast('success', result.record.result);
                void load();
              }} />
            )}
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap' }}>
            <span
              className="tag"
              style={{ color: severityColor(item.severity), borderColor: severityColor(item.severity), whiteSpace: 'nowrap' }}
              title={t('How urgent this is. Critical items block work now; Warning items need attention soon.')}
            >
              {t(item.severity)}
            </span>
            {item.timeoutDecision && <CliPermissionCountdown expiresUtc={item.expiresUtc} active timeoutDecision={item.timeoutDecision} />}
            {item.kind === INBOX_KINDS.landingFailed && item.entityId && (
              <button
                type="button"
                className="btn btn-sm btn-primary"
                disabled={retrying === item.entityId}
                onClick={(e) => { e.stopPropagation(); void retryLanding(item.entityId as string); }}
                title={t('Rebase the mission branch onto its target branch and land it using the vessel\'s landing mode (merge, pull request or merge queue).')}
              >
                {retrying === item.entityId ? t('Landing...') : t('Retry Landing')}
              </button>
            )}
            {(item.kind === INBOX_KINDS.failed || item.kind === INBOX_KINDS.landingFailed) && item.entityId && (
              <>
                <button
                  type="button"
                  className="btn btn-sm inbox-copy-fix-this"
                  onClick={(e) => { e.stopPropagation(); void copyFixThis(item.entityId as string); }}
                  title={t('Copy the black box brief as Markdown, ready to paste into a coding agent.')}
                >
                  {t('Copy Markdown')}
                </button>
                <button
                  type="button"
                  className="btn btn-sm inbox-copy-json"
                  onClick={(e) => { e.stopPropagation(); void copyJson(item.entityId as string); }}
                  title={t('Copy the entry and its versioned record as JSON.')}
                >
                  {t('Copy JSON')}
                </button>
                <button
                  type="button"
                  className="btn btn-sm inbox-ask-armada"
                  onClick={(e) => { e.stopPropagation(); askAboutFailure(item.entityId as string); }}
                  title={t('Open a conversation with a prompt about this failure; nothing is sent until you press Send.')}
                >
                  {t('Ask an executive')}
                </button>
              </>
            )}
            {(item.kind === INBOX_KINDS.failed || item.kind === INBOX_KINDS.landingFailed) && item.entityId && (
              <button type="button" className="btn btn-sm inbox-open-mission" onClick={(e) => { e.stopPropagation(); navigate(inboxItemHref(item)); }} title={t('Click to open the page where you can act on this item.')}>{t('Open Mission')}</button>
            )}
            <InboxAnswers item={item} own={RETRY} onSent={(sent) => settledHere([sent])} onError={setError} onAnswered={() => { void load(); }} />
            {(item.kind === INBOX_KINDS.backgroundJobFailed || item.kind === INBOX_KINDS.keyExpiry || item.kind === INBOX_KINDS.propagationLeft) && (
              <button type="button" className="btn btn-sm" onClick={(e) => { e.stopPropagation(); navigate(inboxItemHref(item)); }} title={t('Click to open the page where you can act on this item.')}>
                {inboxActionLabel(t, item)}
              </button>
            )}
            {isDismissible(item) && (
              <button
                type="button"
                className="btn btn-sm"
                onClick={(e) => { e.stopPropagation(); void dismiss([item]); }}
                title={isDismissibleFailure(item) ? t('Hide this failure from your own list. Nothing is deleted, cancelled or retried, others still see it, and it comes back if it fails again.') : t('Take this notice off your list. Nothing else changes.')}
              >
                {t('Dismiss')}
              </button>
            )}
            {APPROVAL_KINDS.has(item.kind) && (
              <button
                type="button"
                className="btn btn-sm"
                onClick={(e) => { e.stopPropagation(); navigate(inboxItemHref(item)); }}
                title={t('Open the page where you can approve or decide this item.')}
              >
                {inboxActionLabel(t, item)}
              </button>
            )}
            {!isNotice(item) && item.id && <span onClick={(e) => e.stopPropagation()}><SnoozeButton itemId={item.id} onSnoozed={() => { void acted([item]); }} /></span>}
          </div>
        </div>
      </div>
    );
  }

  // While several are picked, each item stands beside its checkbox.
  function pickable(item: InboxItem, index: number, node: ReactNode) {
    if (!picked || !item.id) return node;
    const id = item.id;
    return (
      <div key={inboxItemKey(item, index)} className="inbox-pick">
        <input type="checkbox" checked={picked.includes(id)} aria-label={t('Select {{title}}', { title: inboxItemTitle(t, item) })} onChange={(e) => setPicked(e.target.checked ? [...picked, id] : picked.filter((other) => other !== id))} />
        {node}
      </div>
    );
  }

  // Several items of one kind from one piece of work stand under one line.
  function renderList(groups: InboxItem[][], renderOne: (item: InboxItem, index: number) => ReactNode, openGroups = false) {
    const render = (item: InboxItem, index: number) => pickable(item, index, renderOne(item, index));
    return groups.map((group, index) => (group.length === 1 ? render(group[0], index) : (
      <InboxGroup key={group[0].groupKey} items={group} open={(openGroups && group.length <= DECISION_STEP) || group.some(isWanted) || (!!picked && group.length <= DECISION_STEP)} onSent={(item) => settledHere([item])} onChanged={(left) => { setRefused(left); void acted([]); }}>{group.map(render)}</InboxGroup>
    )));
  }

  function renderDecision(item: InboxItem, index: number) {
    if (isCardItem(item)) return <div key={inboxItemKey(item, index)} id={isWanted(item) ? `item-${wanted}` : undefined}><RequestCard
      item={item}
      onMoved={() => { void load(); }}
      onChanged={(decided) => {
        // Approved, but what it asked for could not be done. Its card is gone, so the page says it.
        if (decided?.status === 'Failed') setRefused((before) => [...before, { item, title: decided.summaryText, reason: decided.errorText || t('The action failed.') }]);
        void acted([item]);
      }}
    /></div>;
    if (isFeedbackItem(item)) return <FeedbackItemCard key={inboxItemKey(item, index)} item={item} highlighted={isWanted(item)} onChanged={() => { void acted([item]); }} onGone={() => { void load(); }} />;
    return renderItem(item, index);
  }

  const counts = useMemo(() => ({
    critical: listed.filter((i) => i.severity === 'Critical').length,
    warning: listed.filter((i) => i.severity === 'Warning').length,
  }), [listed]);

  return (
    <div>
      <PageHeader
        title={t('Needs You')}
        subtitle={t('Everything across the fleet that is waiting on a decision or intervention from you.')}
        actions={(
          <>
            {listed.length > 1 && <button type="button" className="btn btn-sm" aria-pressed={!!picked} onClick={() => setPicked(picked ? null : [])}>{picked ? t('Done') : t('Select several')}</button>}
            <AutoRefreshSelect seconds={refreshSeconds} onChange={setRefreshSeconds} />
            <RefreshButton onRefresh={load} title={t('Reload everything waiting on you from the server now.')} />
          </>
        )}
      />

      <ErrorModal error={error} onClose={() => setError('')} />
      {loadError && <ErrorState message={loadError} onRetry={() => void load()} />}

      {(tier || kindText) && <p className="alert alert-info" role="note">{t('Only: {{name}}', { name: [tier && t(tier.label), kindText && t(kindText)].filter(Boolean).join(', ') })} <button type="button" className="btn btn-sm" onClick={showAll}>{t('Show all')}</button></p>}

      {wanted && known && !loadError && !wantedHere && <AnsweredItemNote itemId={wanted} />}

      <div className="playbook-overview-grid">
        <div className="card playbook-overview-card">
          <span title={t('Everything waiting on a decision or intervention from you.')}>{t('Total')}</span>
          <strong><LoadingValue loading={!loaded}>{known ? listed.length : '-'}</LoadingValue></strong>
        </div>
        <div className="card playbook-overview-card">
          <span title={t('Items blocking work now, such as a failed landing or merge, or an overdue review.')}>{t('Critical')}</span>
          <strong style={{ color: severityColor('Critical') }}><LoadingValue loading={!loaded}>{known ? counts.critical : '-'}</LoadingValue></strong>
        </div>
        <div className="card playbook-overview-card">
          <span title={t('Items that need attention soon, such as a failed mission, a stalled captain or a review waiting for you.')}>{t('Warning')}</span>
          <strong style={{ color: severityColor('Warning') }}><LoadingValue loading={!loaded}>{known ? counts.warning : '-'}</LoadingValue></strong>
        </div>
        <div className="card playbook-overview-card">
          <span title={t('Dashboard notifications you have not read yet. They are kept in this browser only.')}>{t('Unread alerts')}</span>
          <strong>{unreadCount}</strong>
        </div>
      </div>

      {picked && (
        <div className="inbox-bulk" role="group" aria-label={t('Select several')}>
          <strong aria-live="polite">{t('{{count}} selected', { count: pickedItems.length })}</strong>
          <button type="button" className="btn btn-sm" onClick={() => setPicked(selectable.map((item) => item.id as string))}>{t('Select all')}</button>
          {pickedItems.length > 0 && (
            <>
              <button type="button" className="btn btn-sm" onClick={() => setPicked([])}>{t('Clear selection')}</button>
              <AnswerAllButton items={pickedItems} onSent={(item) => settledHere([item])} onChanged={(left) => { setRefused(left); setPicked(left.map(({ item }) => item.id as string)); void acted([]); }} />
              <SnoozeButton itemId={pickedItems.map((item) => item.id as string)} onSnoozed={() => { const aside = pickedItems; setPicked([]); void acted(aside); }} />
            </>
          )}
          {pickedItems.length > 0 && !sharedAnswer(pickedItems) && <span className="text-dim">{t('Requests are approved one at a time, so that each is read.')}</span>}
        </div>
      )}

      <RefusedAnswers refused={refused} onDismiss={() => setRefused([])} />
      <AnsweredElsewhere items={elsewhere} onDismiss={dismissElsewhere} />

      <div ref={listRef}>
      {!known ? (
        !loaded && <LoadingIndicator compact label={t('Loading...')} />
      ) : listed.length === 0 && items.length > 0 ? (
        <div className="playbook-empty-state"><span>{t('Nothing matches this filter.')}</span></div>
      ) : listed.length === 0 ? (
        <div className="playbook-empty-state">
          <strong tabIndex={-1} data-inbox-heading>{t('You are all caught up.')}</strong>
          <span>{t('Nothing needs your attention right now.')}</span>
        </div>
      ) : (
        <>
          {approvals.length > 0 && (
            <section aria-label={t('Waiting for your approval')} style={{ marginBottom: '1rem' }}>
              <h2 tabIndex={-1} data-inbox-heading style={{ fontSize: '1rem', margin: '0 0 0.5rem' }} title={t('Requests that cannot continue until you approve or deny them, such as review gates, deployments and captain tool permissions.')}>{t('Waiting for your approval')} ({approvals.length})</h2>
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
                {renderList(entries.slice(0, entriesShown), renderDecision, true)}
                {entries.length > entriesShown && <button type="button" className="btn btn-sm" onClick={() => setLimit(entriesShown + DECISION_STEP)}>{t('Show more ({{count}} left)', { count: entries.slice(entriesShown).flat().length })}</button>}
              </div>
            </section>
          )}
          {interventions.length > 0 && (
            <section aria-label={t('Needs intervention')}>
              <div className="inbox-section-head">
                <h2 tabIndex={-1} data-inbox-heading title={t('Problems Armada could not resolve on its own, such as failed missions, failed landings or merges, and stalled captains.')}>{t('Needs intervention')} ({interventions.length})</h2>
                {failures.length > 1 && <button type="button" className="btn btn-sm" onClick={() => setConfirmFailures(true)} title={t('Hide every failure in this section from your own list, after you confirm. Nothing is deleted, cancelled or retried, others still see them, and one that fails again comes back.')}>{t('Dismiss all failures')}</button>}
              </div>
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
                {renderList(groupInbox(interventions), renderItem)}
              </div>
            </section>
          )}
          {notices.length > 0 && (
            <section aria-label={t('Good to know')} style={{ marginTop: '1rem' }}>
              <div className="inbox-section-head">
                <h2 tabIndex={-1} data-inbox-heading title={t('Nothing here needs an answer.')}>{t('Good to know')} ({notices.length})</h2>
                <button type="button" className="btn btn-sm" onClick={() => void dismiss()} title={t('Take every notice off your list. An alert about a model is marked as ignored.')}>{t('Dismiss all')}</button>
              </div>
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
                {notices.map(renderItem)}
              </div>
            </section>
          )}
        </>
      )}
      </div>

      <ConfirmDialog
        open={confirmFailures}
        title="Dismiss failures"
        confirmLabel="Dismiss"
        message={t('Hide {{count}} failures from your own list? Some may not have been read yet. Nothing is deleted, cancelled or retried, and others still see them.', { count: failures.length })}
        onConfirm={() => { setConfirmFailures(false); void dismiss(failures); }}
        onCancel={() => setConfirmFailures(false)}
      />

      <InboxAside items={aside} onChanged={() => { void load(); }} />

      {unreadAlerts.length > 0 && (
        <div style={{ marginTop: '1.5rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.5rem' }}>
            <h2 style={{ fontSize: '1rem', margin: 0 }}>
              {allUnreadAlerts.length > unreadAlerts.length
                ? t('Recent alerts ({{shown}} of {{total}})', { shown: unreadAlerts.length.toLocaleString(), total: allUnreadAlerts.length.toLocaleString() })
                : t('Recent alerts ({{count}})', { count: unreadAlerts.length.toLocaleString() })}
            </h2>
            <button className="btn-sm" onClick={markAllRead} title={t('Mark every dashboard notification as read in this browser. Nothing in the Needs You list above changes.')}>
              {t('Mark all read')}
            </button>
          </div>
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem' }}>
            {unreadAlerts.map((n) => {
              const route = notificationRoute(n);
              return (
                <div
                  key={n.id}
                  className={`card${route ? ' clickable' : ''}`}
                  style={{ padding: '0.6rem 0.9rem', cursor: route ? 'pointer' : 'default' }}
                  onClick={() => { markRead(n.id); if (route) navigate(route); }}
                  title={route ? t('Click to mark this alert read and open the related page.') : t('Click to mark this alert read.')}
                >
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '1rem' }}>
                    <div style={{ minWidth: 0 }}>
                      <strong>{n.title}</strong>
                      <div className="text-dim" style={{ marginTop: '0.15rem', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{n.message}</div>
                    </div>
                    <span className="text-dim" style={{ whiteSpace: 'nowrap' }} title={formatDateTime(n.timestampUtc)}>
                      {formatRelativeTime(n.timestampUtc)}
                    </span>
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}
