import { useCallback, useEffect, useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { answerInboxItem, ApiError, getInboxItem } from 'armada-ai-client';
import type { InboxItemDetail, Proposal } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useOptionalNotifications } from '../../context/NotificationContext';
import { permissionName, proposalRuleText, scopeText, whyYouText } from '../../lib/approvals';
import { prettyJson } from '../../lib/askFormat';
import { STANDING_APPROVALS_PATH } from '../../lib/standingApprovals';
import { useEmployeeName } from '../../lib/useEmployeeNames';
import { usePlaceNames } from '../../lib/usePlaceNames';
import EmployeeRef from '../employees/EmployeeRef';
import CopyButton from '../shared/CopyButton';
import ApprovalChoices from './ApprovalChoices';
import ApprovalFacts, { type ApprovalFact } from './ApprovalFacts';
import ApprovalFrame from './ApprovalFrame';
import CompanyStructureRequest, { ADOPT_COMPANY_STRUCTURE } from './CompanyStructureRequest';
import OrganizationRequestDetails from './OrganizationRequestDetails';

interface ProposalApprovalProps {
  proposalId: string;
  /** The copy the caller already has. A list that knows only the id leaves it out. */
  proposal?: Proposal | null;
  /** What to show until the request is read. */
  title?: string;
  onDecided?: (proposal: Proposal | null) => void;
  onSnoozed?: () => void;
  /** Outcome only, below an action's result. */
  compact?: boolean;
  /** Link to the conversation, where the card stands outside it. */
  showThread?: boolean;
}

const STATUS_TITLE: Record<string, string> = {
  pending: 'Waiting for an answer. Nothing has run.',
  approved: 'Approved and starting.',
  rejected: 'Denied. Nothing was run.',
  expired: 'Nobody decided before the proposal expired, so nothing was run.',
  executed: 'The action ran successfully.',
  failed: 'The action was approved but failed when it ran. See the error below.',
  stale: 'What it was based on changed before it ran, so nothing was run.',
};

/** An act that an employee wants to do and may not do alone: who asks, why it asks, why this person, and the answers. */
export default function ProposalApproval({ proposalId, proposal, title, onDecided, onSnoozed, compact, showThread }: ProposalApprovalProps) {
  const { t, formatRelativeTime } = useLocale();
  const { user } = useAuth();
  const summaryId = useId();
  const [detail, setDetail] = useState<InboxItemDetail | null>(null);
  // Answered, or not a request this person may answer.
  const [closed, setClosed] = useState(false);
  const [unread, setUnread] = useState(false);
  const waits = !proposal || String(proposal.status).toLowerCase() === 'pending';

  const read = useCallback(async () => {
    try {
      setDetail(await getInboxItem(proposalId));
      setUnread(false);
    } catch (err: unknown) {
      if (err instanceof ApiError && (err.status === 404 || err.status === 403)) setClosed(true);
      else setUnread(true);
    }
  }, [proposalId]);
  useEffect(() => { if (waits) void read(); }, [read, waits]);

  const shown = waits ? detail?.proposal ?? proposal ?? null : proposal!;
  const status = String(shown?.status ?? 'Pending');
  const normalized = status.toLowerCase();
  const pending = normalized === 'pending';
  const executiveId = shown?.executiveId ?? shown?.employeeId;
  const asker = shown?.employeeId ?? executiveId;
  const askerName = useEmployeeName(pending ? asker : null);
  const executiveName = useEmployeeName(pending && executiveId !== asker ? executiveId : null);
  const allow = shown?.standingAllow;
  const placeName = usePlaceNames(allow?.scopes ?? []);
  const canAnswer = pending && !closed && (!!detail || unread);
  const others = (shown?.approvers ?? []).filter((approver) => approver.id !== user?.user?.id);
  const notifications = useOptionalNotifications();

  async function answer(option: 'approve' | 'deny' | 'approve_and_allow', reason?: string) {
    try {
      // An approval runs only what this card shows: a proposal that changed since is refused (ProposalChanged) and read again.
      const result = await answerInboxItem(proposalId, { option, reason: reason || null, confirm: option === 'approve_and_allow' || undefined, ...(option !== 'deny' && shown?.argumentsBasis ? { argumentsBasis: shown.argumentsBasis } : {}) });
      onDecided?.(result.proposal ?? null);
      // Allowing from now on changes what the employee may do, so it says it was done, as the phone does.
      if (option === 'approve_and_allow') notifications?.pushToast('success', t('Approved "{{title}}" and allowed it from now on.', { title: shown?.summaryText || shown?.toolName || proposalId }));
      if (!proposal) await read();
    } catch (err: unknown) {
      // What the answer was based on changed, or somebody else was faster: show how it stands now.
      if (err instanceof ApiError && err.status === 409) void read();
      throw err;
    }
  }

  const reorganizes = shown?.toolName === ADOPT_COMPANY_STRUCTURE;
  const facts: ApprovalFact[] = [];
  if (pending && shown) {
    if (asker) facts.push({ key: 'asker', label: t('Asked by'), value: <><EmployeeRef name={askerName ?? asker} id={asker} />{executiveName && executiveId && <> {t('for')} <EmployeeRef name={executiveName} id={executiveId} /></>}</> });
    if (detail?.waitingPeerName) facts.push({ key: 'peer', label: t('Who is waiting'), value: t('{{name}}, an agent from outside. Its task goes on once this is answered.', { name: detail.waitingPeerName }) });
    if (shown.createdUtc) facts.push({ key: 'since', label: t('Asked'), value: formatRelativeTime(shown.createdUtc) });
    const because = whyYouText(t, shown.approvers, user?.user?.id);
    if (because) facts.push({ key: 'you', label: t('Why you'), value: because });
    if (shown.reasonText) facts.push({ key: 'words', label: t('What it recommends'), value: reorganizes ? <CompanyStructureRequest text={shown.reasonText} /> : <span className="approval-words">{shown.reasonText}</span> });
    facts.push({ key: 'rule', label: t('Why it asks'), value: proposalRuleText(t, shown, placeName) });
    if (others.length > 0) facts.push({ key: 'others', label: canAnswer ? t('Others who can answer') : t('Who can answer'), value: others.map((approver) => approver.name).join(', ') });
    if (shown.missionId) facts.push({ key: 'mission', label: t('Mission'), value: <Link to={`/missions/${encodeURIComponent(shown.missionId)}`}>{t('Open Mission')}</Link> });
    if (showThread && shown.conversationId) facts.push({ key: 'thread', label: t('Conversation'), value: <Link to={`/conversations/${encodeURIComponent(shown.conversationId)}`}>{t('Open conversation')}</Link> });
  }

  const args = prettyJson(shown?.argumentsText);
  const result = prettyJson(shown?.resultText);
  const summary = reorganizes ? t('Reorganize into the company structure') : shown?.summaryText || title || shown?.toolName || '';

  return (
    <ApprovalFrame
      name={t('Request: {{summary}}', { summary })}
      label={pending ? t('Approval needed') : t('Action')}
      tool={shown?.toolName}
      status={normalized}
      statusLabel={t(normalized === 'rejected' ? 'Denied' : status)}
      statusTitle={STATUS_TITLE[normalized] ? t(STATUS_TITLE[normalized]) : undefined}
      pending={pending}
      compact={compact}
    >
      {summary && <p id={summaryId} className="ask-confirm-summary">{summary}</p>}
      <ApprovalFacts facts={facts} />
      {shown?.standingApprovalId && (
        <p className="ask-confirm-outcome text-dim" role="note">
          {t('Approved at once by auto-approve, in the name of the person who turned it on.')} <Link to={STANDING_APPROVALS_PATH}>{t('See auto-approve')}</Link>
        </p>
      )}
      {pending && shown && <OrganizationRequestDetails proposal={shown} canAnswer={canAnswer} onApproved={(decided) => { onDecided?.(decided); void read(); }} />}
      {shown?.diffText && (
        <details className="ask-confirm-details">
          <summary>{t('What would change')} (+{shown.linesAdded ?? 0} -{shown.linesRemoved ?? 0})</summary>
          <pre className="ask-confirm-pre">{shown.diffText}</pre>
        </details>
      )}
      {args && args !== '{}' && (
        <details className="ask-confirm-details">
          <summary title={t('Show the exact values this action runs with.')}>{t('Exact arguments')}</summary>
          <div className="ask-confirm-pre-wrap">
            <pre className="ask-confirm-pre">{args}</pre>
            <CopyButton text={shown?.argumentsText ?? ''} title={t('Copy the tool arguments JSON to the clipboard.')} />
          </div>
        </details>
      )}
      {pending && shown?.expiresUtc && <p className="text-dim ask-confirm-outcome">{t('Nothing runs until somebody approves. The offer ends {{time}}.', { time: formatRelativeTime(shown.expiresUtc) })}</p>}
      {canAnswer && (
        <ApprovalChoices
          itemId={proposalId}
          describedBy={summaryId}
          onApprove={() => answer('approve')}
          onDeny={(reason) => answer('deny', reason)}
          onSnoozed={onSnoozed}
          always={allow && {
            ready: true,
            onConfirm: () => answer('approve_and_allow'),
            body: (
              <>
                <ApprovalFacts facts={[
                  { key: 'who', label: t('Who'), value: allow.employeeName },
                  { key: 'what', label: t('May do without asking'), value: permissionName(t, allow.kind) },
                  { key: 'where', label: t('Where'), value: scopeText(t, allow.scopes, placeName) },
                  { key: 'before', label: t('Requests like this so far'), value: t('{{approved}} approved, {{denied}} denied', { approved: allow.approvedBefore, denied: allow.deniedBefore }) },
                ]} />
                {detail?.waitingPeerName && <p className="alert alert-warning" role="note">{t('What you allow here, {{name}} can have it do from now on too, and nobody is asked.', { name: detail.waitingPeerName })}</p>}
                <p className="text-dim">{t('You may be asked for your password. You can take this back at any time.')} <Link to={`/employees/${encodeURIComponent(allow.employeeId)}?tab=authority`}>{t('See its permissions')}</Link></p>
              </>
            ),
          }}
        />
      )}
      {pending && closed && <p className="ask-confirm-outcome text-dim">{t('Waiting for somebody who may decide.')}</p>}

      {normalized === 'approved' && <p className="ask-confirm-outcome text-dim">{t('Approved. Running now...')}</p>}
      {normalized === 'rejected' && <p className="ask-confirm-outcome text-dim">{t('Denied. Nothing was run.')}{shown?.decisionReason ? ` ${shown.decisionReason}` : ''}</p>}
      {normalized === 'expired' && <p className="ask-confirm-outcome text-dim">{t('Expired without running.')}</p>}
      {normalized === 'stale' && <p className="ask-confirm-outcome text-dim">{t('What it was based on changed before it ran, so nothing was run.')}</p>}
      {normalized === 'executed' && (
        <div className="ask-confirm-outcome is-success">
          <span>{shown?.executedUtc ? t('Ran {{time}}.', { time: formatRelativeTime(shown.executedUtc) }) : t('Ran successfully.')}</span>
          {result && <details className="ask-confirm-details"><summary title={t('Show what the tool returned when it ran.')}>{t('Result')}</summary><pre className="ask-confirm-pre">{result}</pre></details>}
        </div>
      )}
      {normalized === 'failed' && <div className="ask-confirm-outcome is-failed" role="alert">{shown?.errorText || t('The action failed.')}</div>}
    </ApprovalFrame>
  );
}
