import { useCallback, useState, type ReactNode } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateConsults, enumerateDisputes, enumerateEscalations, enumerateMessageThreads } from 'armada-ai-client';
import type { Consult, ConsultState, Dispute, DisputeState, EnumerationResult, Escalation, EscalationState, MessageThread, MessageThreadState, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import {
  CONSULT_STATE_HELP_TEXT, CONSULT_STATE_TEXT, CONSULT_STATES, consultHref, DISPUTE_STATE_TEXT, disputeDecisionText, ESCALATION_LEVEL_TEXT, ESCALATION_STATE_TEXT, escalationAnswerText, escalationHref, findingHref, messageThreadHref,
  THREAD_STATE_HELP_TEXT, THREAD_STATE_TEXT,
} from '../../lib/feedback';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';
import Actor, { useActorNames, type ActorNames } from './Actor';
import StateTag, { type Tone } from './StateTag';

export interface FeedbackTableProps {
  tableKey: string;
  employeeId?: string | null;
  lineageId?: string | null;
  /** More filters in front of the state. */
  filters?: ReactNode;
}

interface ListProps<T extends { id: string }, S extends string> extends FeedbackTableProps {
  read: (page: PageParams & { status?: S | null; employeeId?: string | null; lineageId?: string | null }) => Promise<EnumerationResult<T>>;
  failure: string;
  /** Events that change the list. */
  prefix: string;
  states: Record<S, string>;
  href: (row: T) => string;
  employeesOf: (row: T) => (string | null | undefined)[];
  columns: (names: ActorNames) => DataTableColumn<T>[];
  ariaLabel: string;
  emptyMessage: string;
}

/** One list of the Feedback tab: the server pages it, a state filters it, and a row opens its page. */
function FeedbackList<T extends { id: string }, S extends string>({ tableKey, employeeId, lineageId, filters, read, failure, prefix, states, href, employeesOf, columns, ariaLabel, emptyMessage }: ListProps<T, S>) {
  const { t } = useLocale();
  const navigate = useNavigate();
  const [state, setState] = useState<S | ''>('');
  const page = useCallback((params: PageParams) => read({ ...params, employeeId, lineageId, status: state || null }), [read, employeeId, lineageId, state]);
  const table = useServerTable(page, tableKey, failure);
  useLiveRefresh([prefix], () => { void table.reload(); });
  const names = useActorNames(table.rows.flatMap(employeesOf));
  return (
    <>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable
        tableKey={tableKey} columns={columns(names)} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(href(row))}
        pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={ariaLabel} emptyMessage={state ? t('Nothing is in this state.') : emptyMessage}
        toolbarExtra={(
          <>
            {filters}
            <label className="table-toolbar-check">{t('Show')}{' '}
              <select className="filter-select" value={state} onChange={(e) => setState(e.target.value as S | '')}>
                <option value="">{t('All')}</option>
                {(Object.keys(states) as S[]).map((value) => <option key={value} value={value}>{t(states[value])}</option>)}
              </select>
            </label>
          </>
        )}
      />
    </>
  );
}

/** A column with how long ago something happened. */
function useWhen() {
  const { formatRelativeTime, formatDateTime } = useLocale();
  return function when<T>(key: string, label: string, utc: (row: T) => string | null | undefined): DataTableColumn<T> {
    return { key, label, cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => { const value = utc(row); return value ? formatDateTime(value) : ''; }, render: (row) => { const value = utc(row); return value ? formatRelativeTime(value) : '-'; } };
  };
}

const ident = (href: string, text: string) => <div className="feedback-cell"><Link to={href} onClick={(e) => e.stopPropagation()}>{text}</Link></div>;

export function DisputesTable(props: FeedbackTableProps) {
  const { t } = useLocale();
  const when = useWhen();
  return (
    <FeedbackList<Dispute, DisputeState>
      {...props} read={enumerateDisputes} failure={t('The disputes could not be read.')} prefix="dispute." states={DISPUTE_STATE_TEXT} href={(row) => findingHref(row.id)} ariaLabel={t('Disputes')}
      employeesOf={(row) => [row.author.employeeId, row.addressee.employeeId, row.holderEmployeeId, row.decidedByEmployeeId]}
      emptyMessage={t('Nobody disagrees. When an employee rejects a finding and its author stands by it, the dispute appears here.')}
      columns={(names) => [
        { key: 'subject', label: t('What it is about'), required: true, render: (row) => ident(findingHref(row.id), row.subject) },
        { key: 'author', label: t('Raised the finding'), render: (row) => <Actor employeeId={row.author.employeeId} names={names} empty={t('A person')} /> },
        { key: 'addressee', label: t('Does not agree'), render: (row) => <Actor employeeId={row.addressee.employeeId} names={names} empty={t('A person')} /> },
        { key: 'decider', label: t('Who decides'), render: (row) => (row.state === 'Decided' ? <Actor employeeId={row.decidedByEmployeeId} userId={row.decidedByUserId} names={names} /> : row.state === 'Open' ? <Actor employeeId={row.holderEmployeeId} names={names} empty={t('A person')} /> : '-') },
        { key: 'decision', label: t('Decision'), cellTitle: (row) => row.decisionReason ?? '', render: (row) => { const text = disputeDecisionText(row.decision); return text ? t(text) : '-'; } },
        { key: 'state', label: t('Status'), render: (row) => <StateTag state={row.state} label={DISPUTE_STATE_TEXT[row.state]} /> },
        when('when', t('Since'), (row) => row.createdUtc),
      ]}
    />
  );
}

export function EscalationsTable(props: FeedbackTableProps) {
  const { t } = useLocale();
  const when = useWhen();
  return (
    <FeedbackList<Escalation, EscalationState>
      {...props} read={enumerateEscalations} failure={t('The questions could not be read.')} prefix="escalation." states={ESCALATION_STATE_TEXT} href={(row) => escalationHref(row.id)} ariaLabel={t('Escalations')}
      employeesOf={(row) => [row.employeeId, row.holderEmployeeId, row.answeredByEmployeeId]}
      emptyMessage={t('No employee needed help. When one cannot settle something, it asks its manager, and the question appears here.')}
      columns={(names) => [
        { key: 'question', label: t('Question'), required: true, render: (row) => <>{ident(escalationHref(row.id), row.question)}{row.blocking && row.state === 'Open' && <div className="text-dim">{t('The work stands still until it is answered.')}</div>}</> },
        { key: 'asker', label: t('Asked by'), render: (row) => <Actor employeeId={row.employeeId} names={names} /> },
        { key: 'holder', label: t('Who answers'), render: (row) => (row.state === 'Answered' ? <Actor employeeId={row.answeredByEmployeeId} userId={row.answeredByUserId} names={names} /> : row.state === 'Open' ? <Actor employeeId={row.holderEmployeeId} names={names} empty={t(ESCALATION_LEVEL_TEXT[row.level])} /> : '-') },
        { key: 'answer', label: t('Answer'), cellTitle: (row) => escalationAnswerText(row) ?? '', render: (row) => <div className="feedback-cell">{escalationAnswerText(row) ?? '-'}</div> },
        { key: 'state', label: t('Status'), render: (row) => <StateTag state={row.state} label={ESCALATION_STATE_TEXT[row.state]} /> },
        when('when', t('Asked'), (row) => row.createdUtc),
      ]}
    />
  );
}

const CONSULT_TONES: Partial<Record<ConsultState, Tone>> = { Answered: 'complete' };

export function ConsultsTable(props: FeedbackTableProps) {
  const { t } = useLocale();
  const when = useWhen();
  return (
    <FeedbackList<Consult, ConsultState>
      {...props} read={enumerateConsults} failure={t('The consults could not be read.')} prefix="consult." states={CONSULT_STATE_TEXT} href={(row) => consultHref(row.id)} ariaLabel={t('Consults')}
      employeesOf={(row) => [row.askerEmployeeId, row.employeeId]}
      emptyMessage={t('No employee asked another one yet. A consult is one question to a colleague with one answer.')}
      columns={(names) => [
        { key: 'question', label: t('Question'), required: true, render: (row) => ident(consultHref(row.id), row.questionText) },
        { key: 'asker', label: t('Asked by'), render: (row) => <Actor employeeId={row.askerEmployeeId} name={row.askerName} names={names} /> },
        { key: 'employee', label: t('Asked'), render: (row) => <Actor employeeId={row.employeeId} name={row.employeeName} names={names} /> },
        { key: 'answer', label: t('Answer'), cellTitle: (row) => row.answerText ?? '', render: (row) => <div className="feedback-cell">{row.answerText ?? '-'}</div> },
        { key: 'state', label: t('Status'), render: (row) => <StateTag state={row.state} tone={CONSULT_TONES[row.state]} label={CONSULT_STATE_TEXT[row.state] ?? row.state} help={CONSULT_STATE_HELP_TEXT[row.state]} /> },
        when('when', t('When'), (row) => row.createdUtc),
      ]}
    />
  );
}

export const THREAD_TONES: Record<MessageThreadState, Tone> = { Open: 'working', Frozen: 'review', Closed: 'cancelled' };

export function MessageThreadsTable(props: FeedbackTableProps) {
  const { t, locale } = useLocale();
  const when = useWhen();
  return (
    <FeedbackList<MessageThread, MessageThreadState>
      {...props} read={enumerateMessageThreads} failure={t('The messages could not be read.')} prefix="message." states={THREAD_STATE_TEXT} href={(row) => messageThreadHref(row.id)} ariaLabel={t('Messages')}
      employeesOf={(row) => [row.createdByEmployeeId]}
      emptyMessage={t('Nobody wrote a message yet. To leave one for an employee, open its page.')}
      columns={(names) => [
        { key: 'subject', label: t('Subject'), required: true, render: (row) => ident(messageThreadHref(row.id), row.subject) },
        { key: 'who', label: t('Started by'), render: (row) => <Actor employeeId={row.createdByEmployeeId} userId={row.createdByUserId} names={names} /> },
        { key: 'count', label: t('Messages'), render: (row) => row.messageCount.toLocaleString(locale) },
        { key: 'state', label: t('Status'), render: (row) => <StateTag state={row.state} tone={THREAD_TONES[row.state]} label={THREAD_STATE_TEXT[row.state]} help={THREAD_STATE_HELP_TEXT[row.state]} /> },
        when('when', t('Last message'), (row) => row.lastMessageUtc),
      ]}
    />
  );
}
