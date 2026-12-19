import { useCallback, useState, type ReactNode } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateFindings } from 'armada-ai-client';
import type { Finding, FindingQuery, FindingState, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { disputeDecisionText, FINDING_DISPOSITION_TEXT, FINDING_SEVERITY_TEXT, FINDING_STATE_HELP_TEXT, FINDING_STATE_TEXT, FINDING_STATES, findingCheckText, findingHref, findingPlace, findingTitle, FINDING_SUBJECT_TEXT } from '../../lib/feedback';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';
import Actor, { useActorNames } from './Actor';
import StateTag, { type Tone } from './StateTag';
import { useDisputes } from './useDisputes';

const FINDING_TONES: Record<FindingState, Tone> = { Open: 'review', Answered: 'working', Reopened: 'review', Disputed: 'failed', Closed: 'complete' };

export function FindingStateTag({ state }: { state: FindingState }) {
  return <StateTag state={state} tone={FINDING_TONES[state]} label={FINDING_STATE_TEXT[state] ?? state} help={FINDING_STATE_HELP_TEXT[state]} />;
}

/** A fix that is not accepted goes back; a rejection or a deferral that is not accepted becomes a dispute. */
export function wasDisputed(row: Pick<Finding, 'state' | 'disputeUpheld' | 'verification' | 'disposition'>): boolean {
  return row.state === 'Disputed' || row.disputeUpheld != null || (row.verification === 'Reopened' && row.disposition !== 'Fixed');
}

interface FindingsTableProps {
  tableKey: string;
  /** What the findings belong to. */
  of?: Pick<FindingQuery, 'employeeId' | 'lineageId' | 'missionId' | 'voyageId'>;
  emptyMessage: string;
  /** More filters in front of the state. */
  filters?: ReactNode;
  /** Called with the number of findings of `of` once it is known, whatever the state filter shows. */
  onTotal?: (total: number) => void;
}

/** Findings, one row each: who raised it, who has to answer, what was answered, whether that was accepted, and who decided. */
export default function FindingsTable({ tableKey, of, emptyMessage, filters, onTotal }: FindingsTableProps) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const navigate = useNavigate();
  const [state, setState] = useState<FindingState | 'Unsettled' | ''>('');
  const { employeeId, lineageId, missionId, voyageId } = of ?? {};
  const read = useCallback(async (page: PageParams) => {
    const found = await enumerateFindings({ ...page, employeeId, lineageId, missionId, voyageId, status: state && state !== 'Unsettled' ? state : null, unsettledOnly: state === 'Unsettled' });
    if (!state) onTotal?.(found.totalRecords ?? found.objects.length);
    return found;
  }, [employeeId, lineageId, missionId, voyageId, state, onTotal]);
  const table = useServerTable(read, tableKey, t('The findings could not be read.'));
  useLiveRefresh(['finding.', 'dispute.'], () => { void table.reload(); });
  const disputes = useDisputes(table.rows.filter(wasDisputed).map((row) => row.id), table.rows.map((row) => row.lastUpdateUtc).join());
  const names = useActorNames([...table.rows.flatMap((row) => [row.authorEmployeeId, row.addresseeEmployeeId]), ...[...disputes.values()].flatMap((dispute) => [dispute.decidedByEmployeeId, dispute.holderEmployeeId])]);

  function decided(row: Finding): ReactNode {
    const dispute = disputes.get(row.id);
    if (!dispute) return '-';
    if (dispute.state !== 'Decided') return <span className="text-dim">{dispute.holderEmployeeId ? <>{t('Waits for')} <Actor employeeId={dispute.holderEmployeeId} names={names} /></> : t('Waits for a person')}</span>;
    return <><Actor employeeId={dispute.decidedByEmployeeId} userId={dispute.decidedByUserId} names={names} /><div className="text-dim">{t(disputeDecisionText(dispute.decision) ?? '')}</div></>;
  }

  const columns: DataTableColumn<Finding>[] = [
    {
      key: 'finding', label: t('Finding'), required: true,
      render: (row) => <><div className="feedback-cell"><Link to={findingHref(row.id)} onClick={(e) => e.stopPropagation()}>{findingTitle(row)}</Link></div><div className="text-dim">{findingPlace(row) ?? t(FINDING_SUBJECT_TEXT[row.subjectKind] ?? row.subjectKind)}{row.severity === 'Blocking' && ` · ${t(FINDING_SEVERITY_TEXT.Blocking)}`}</div></>,
    },
    { key: 'author', label: t('Raised by'), render: (row) => <Actor employeeId={row.authorEmployeeId} name={row.authorEmployeeName} userId={row.authorUserId} names={names} /> },
    { key: 'addressee', label: t('Addressed to'), headerTitle: t('Who has to answer it.'), render: (row) => <Actor employeeId={row.addresseeEmployeeId} name={row.addresseeEmployeeName} userId={row.addresseeUserId} names={names} /> },
    { key: 'disposition', label: t('Answer'), headerTitle: t('What was done about it'), cellTitle: (row) => row.dispositionReason ?? '', render: (row) => (row.disposition ? t(FINDING_DISPOSITION_TEXT[row.disposition]) : <span className="text-dim">{t('None yet')}</span>) },
    { key: 'verification', label: t('Check'), headerTitle: t('Whether the one who raised it accepted the answer.'), render: (row) => { const text = findingCheckText(row); return text ? t(text) : <span className="text-dim">{t('Not yet')}</span>; } },
    { key: 'decided', label: t('Decided by'), headerTitle: t('Who decided when the two sides did not agree.'), render: decided },
    { key: 'state', label: t('Status'), render: (row) => <FindingStateTag state={row.state} /> },
    { key: 'when', label: t('Raised'), cellClassName: 'text-dim cell-nowrap', defaultHidden: !!of, cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
  ];

  return (
    <>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable
        tableKey={tableKey} columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(findingHref(row.id))}
        pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Findings')} emptyMessage={state ? t('No finding is in this state.') : emptyMessage}
        toolbarExtra={(
          <>
            {filters}
            <label className="table-toolbar-check">{t('Show')}{' '}
              <select className="filter-select" value={state} onChange={(e) => setState(e.target.value as FindingState | 'Unsettled' | '')}>
                <option value="">{t('All')}</option>
                <option value="Unsettled">{t('Everything not settled')}</option>
                {FINDING_STATES.map((value) => <option key={value} value={value}>{t(FINDING_STATE_TEXT[value])}</option>)}
              </select>
            </label>
          </>
        )}
      />
    </>
  );
}
