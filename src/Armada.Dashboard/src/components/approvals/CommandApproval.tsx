import { useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { decideCliPermissionRequest } from 'armada-ai-client';
import type { CliPermissionDecisionRequest, CliPermissionRequest, CliPermissionRuleScope } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { prettyJson } from '../../lib/askFormat';
import { bypassWarning, decisionSourceText, isPendingRequest, requestStatusLabel } from '../../lib/cliPermissions';
import { useEmployeeName } from '../../lib/useEmployeeNames';
import CliPermissionCountdown from '../cliPermissions/CliPermissionCountdown';
import EmployeeRef from '../employees/EmployeeRef';
import CopyButton from '../shared/CopyButton';
import ApprovalChoices from './ApprovalChoices';
import ApprovalFacts, { type ApprovalFact } from './ApprovalFacts';
import ApprovalFrame from './ApprovalFrame';

interface CommandApprovalProps {
  request: CliPermissionRequest;
  onDecided?: (updated: CliPermissionRequest) => void;
  onSnoozed?: () => void;
  highlighted?: boolean;
  /** Link to the conversation, where the card stands outside it. */
  showThread?: boolean;
  collapsible?: boolean;
}

const STATUS_TITLE: Record<string, string> = {
  pending: 'Waiting for an answer. If nobody answers in time, the run is stopped with its work kept until somebody does.',
  allowed: 'The call was allowed and the captain ran it.',
  denied: 'The call was denied and did not run.',
  expired: 'Nobody decided before the timeout, so the call was denied and did not run.',
  cancelled: 'The turn or mission ended, or the captain withdrew the call, before a decision.',
};

/** A command, a file edit or a web request that a captain's own CLI holds until a person answers. */
export default function CommandApproval({ request, onDecided, onSnoozed, highlighted, showThread, collapsible }: CommandApprovalProps) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const summaryId = useId();
  const patternId = useId();
  const status = String(request.status || '');
  const normalized = status.toLowerCase();
  const pending = isPendingRequest(request);
  const summary = (request.summaryText ?? '').trim();
  const input = prettyJson(request.inputText);
  const decidedHow = pending ? null : decisionSourceText(t, request);
  const employeeName = useEmployeeName(request.employeeId);
  const [pattern, setPattern] = useState(request.suggestedRule || request.toolName || '');
  const [scope, setScope] = useState<CliPermissionRuleScope>(request.captainId ? 'Captain' : request.vesselId ? 'Vessel' : 'Global');
  const [everything, setEverything] = useState(!request.canRemember);

  async function decide(body: CliPermissionDecisionRequest) {
    const updated = await decideCliPermissionRequest(request.id, body);
    if (updated) onDecided?.(updated);
  }

  const facts: ApprovalFact[] = [];
  const captain = request.captainName || request.captainId;
  if (captain) facts.push({ key: 'captain', label: t('Asked by'), value: request.captainId ? <Link to={`/captains/${encodeURIComponent(request.captainId)}`}>{captain}</Link> : captain });
  if (request.employeeId) facts.push({ key: 'employee', label: t('Employee'), value: <EmployeeRef name={employeeName ?? request.employeeId} id={request.employeeId} /> });
  if (request.vesselId) facts.push({ key: 'vessel', label: t('Vessel'), value: <Link to={`/vessels/${encodeURIComponent(request.vesselId)}`}>{request.vesselName || request.vesselId}</Link> });
  if (request.missionId) facts.push({ key: 'mission', label: t('Mission'), value: <Link to={`/missions/${encodeURIComponent(request.missionId)}`}>{request.missionTitle || request.missionId}</Link> });
  if (showThread && request.conversationId) facts.push({ key: 'thread', label: t('Conversation'), value: <Link to={`/conversations/${encodeURIComponent(request.conversationId)}`}>{request.conversationTitle || request.conversationId}</Link> });
  if (pending) facts.push({ key: 'rule', label: t('Why it asks'), value: t('Its command policy is Approve in Armada, and no saved rule covers this command.') });
  if (pending && request.canDecide) facts.push({ key: 'you', label: t('Why you'), value: t('You are responsible for this work, approve for its executive or administer this tenant.') });
  if (request.createdUtc) facts.push({ key: 'when', label: t('Asked'), value: <time dateTime={request.createdUtc} title={formatDateTime(request.createdUtc)}>{formatRelativeTime(request.createdUtc)}</time> });

  return (
    <ApprovalFrame
      id={`cli-permission-${request.id}`}
      name={t('Command: {{tool}}', { tool: request.toolName })}
      label={pending ? t('Approval needed') : t('Command')}
      tool={request.toolName || t('tool')}
      status={normalized}
      statusLabel={requestStatusLabel(t, status)}
      statusTitle={STATUS_TITLE[normalized] ? t(STATUS_TITLE[normalized]) : undefined}
      pending={pending}
      highlighted={highlighted}
      collapsible={collapsible}
      line={summary}
      headerExtra={<CliPermissionCountdown expiresUtc={request.expiresUtc} active={pending} timeoutDecision={request.timeoutDecision} parkedUtc={request.parkedUtc} />}
    >
      {summary && (
        <div className="ask-confirm-pre-wrap cli-perm-summary">
          <pre id={summaryId} className="ask-confirm-pre">{summary}</pre>
          <CopyButton text={summary} title={t('Copy the command or summary of this request to the clipboard.')} />
        </div>
      )}
      <ApprovalFacts facts={facts} />
      {input && input !== '{}' && (
        <details className="ask-confirm-details">
          <summary title={t('Show the full tool input the captain sent, as JSON. Secrets are redacted.')}>{t('Input')}</summary>
          <div className="ask-confirm-pre-wrap">
            <pre className="ask-confirm-pre">{input}</pre>
            <CopyButton text={request.inputText ?? ''} title={t('Copy the tool input JSON to the clipboard.')} />
          </div>
        </details>
      )}
      {pending && request.canDecide && (
        <ApprovalChoices
          itemId={request.id}
          describedBy={summary ? summaryId : undefined}
          onApprove={() => decide({ decision: 'AllowOnce' })}
          onDeny={(reason) => decide(reason ? { decision: 'Deny', message: reason } : { decision: 'Deny' })}
          onSnoozed={onSnoozed}
          always={request.canRemember || request.canAllowForConversation ? {
            ready: everything || !!pattern.trim(),
            danger: everything,
            onConfirm: () => decide(everything ? { decision: 'AllowForConversation' } : { decision: 'AllowAndRemember', rulePattern: pattern.trim(), ruleScope: scope }),
            body: (
              <>
                {request.canRemember && request.canAllowForConversation && (
                  <fieldset className="form-fieldset">
                    <legend>{t('What to allow')}</legend>
                    <label className="checkbox-row"><input type="radio" name={`${patternId}-what`} checked={!everything} onChange={() => setEverything(false)} /> <span>{t('Commands like this one')}</span></label>
                    <label className="checkbox-row"><input type="radio" name={`${patternId}-what`} checked={everything} onChange={() => setEverything(true)} /> <span>{t('Every command in this conversation')}</span></label>
                  </fieldset>
                )}
                {everything ? <p className="cli-perm-bypass-warning">{bypassWarning(t)}</p> : (
                  <>
                    <div className="form-group">
                      <label htmlFor={patternId}>{t('Rule pattern')}</label>
                      <input id={patternId} className="mono" value={pattern} onChange={(e) => setPattern(e.target.value)} aria-describedby={`${patternId}-help`} title={t('Which commands the saved rule covers. The suggestion fits this one.')} />
                      <span id={`${patternId}-help`} className="text-dim form-help">{t('Claude Code permission rule syntax, for example Bash(git status:*) or WebFetch(domain:example.com).')}</span>
                    </div>
                    <div className="form-group">
                      <label htmlFor={`${patternId}-scope`}>{t('Remember for')}</label>
                      <select id={`${patternId}-scope`} value={scope} onChange={(e) => setScope(e.target.value as CliPermissionRuleScope)} title={t('Who the saved rule covers: this captain, this employee, this vessel, or everybody in the tenant.')}>
                        {request.captainId && <option value="Captain">{request.captainName ? t('Captain {{name}}', { name: request.captainName }) : t('This captain')}</option>}
                        {request.employeeId && <option value="Employee">{employeeName ? t('Employee {{name}}', { name: employeeName }) : t('This employee')}</option>}
                        {request.vesselId && <option value="Vessel">{request.vesselName ? t('Vessel {{name}}', { name: request.vesselName }) : t('This vessel')}</option>}
                        <option value="Global">{t('Everywhere (global)')}</option>
                      </select>
                    </div>
                  </>
                )}
                <p className="text-dim">{everything
                  ? t('This applies only to this conversation. Change it back any time in the conversation header (CLI tools).')
                  : <>{t('You can take this back at any time.')} <Link to="/server?tab=security&part=cli-permissions">{t('See the saved rules')}</Link></>}</p>
              </>
            ),
          } : null}
        />
      )}
      {pending && !request.canDecide && <p className="ask-confirm-outcome text-dim">{t('Waiting for somebody who may decide.')}</p>}
      {!pending && (
        <div className={`ask-confirm-outcome cli-perm-outcome${normalized === 'allowed' ? ' is-success' : normalized === 'denied' ? ' is-failed' : ' text-dim'}`}>
          <span>
            {normalized === 'allowed' && t('Allowed. The captain ran the tool.')}
            {normalized === 'denied' && t('Denied. The tool did not run.')}
            {normalized === 'expired' && t('Expired without a decision. The tool did not run.')}
            {normalized === 'cancelled' && t('Cancelled. The turn ended before a decision.')}
          </span>
          {decidedHow && <span className="text-dim"> {decidedHow}</span>}
          {request.decidedUtc && <span className="text-dim"> <time dateTime={request.decidedUtc} title={formatDateTime(request.decidedUtc)}>{formatRelativeTime(request.decidedUtc)}</time></span>}
          {request.decisionMessage && <p className="cli-perm-decision-message">{t('Message: {{text}}', { text: request.decisionMessage })}</p>}
        </div>
      )}
    </ApprovalFrame>
  );
}
