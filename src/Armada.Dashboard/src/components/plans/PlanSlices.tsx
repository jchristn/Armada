import { useId, useState } from 'react';
import type { PlanFitReport, SliceFit } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { describeCaptainTarget } from '../../lib/captainTarget';
import { blocksDispatch, fitSentences, otherFindings, planFitSummary, sizeWords, SLICE_CHOICE_TEXT } from '../../lib/sliceFitWords';
import { readableNumber } from '../../lib/planReview';
import EmployeeRef from '../employees/EmployeeRef';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import FitMark from './FitMark';
import './Plans.css';

interface PlanSlicesProps {
  report: PlanFitReport;
  /** Change who does a slice; without it the table only shows. */
  onChange?: (slice: SliceFit) => void;
  captainName?: (id: string) => string | null | undefined;
}

/** The slices of a plan, one row each: who does it, on what, how large it is, who checks it and whether it fits. */
export default function PlanSlices({ report, onChange, captainName }: PlanSlicesProps) {
  const { t } = useLocale();
  const id = useId();
  // What a person opened or closed; a slice that stops the plan is open until somebody closes it.
  const [toggled, setToggled] = useState<Record<number, boolean>>({});
  const isOpen = (slice: SliceFit) => toggled[slice.slice] ?? blocksDispatch(slice.result);
  const summary = planFitSummary(report, t);
  const findings = otherFindings(report);

  const columns: DataTableColumn<SliceFit>[] = [
    { key: 'slice', label: t('Slice'), required: true, render: (row) => <span className="plan-slice-title"><span className="text-dim">{row.slice}.</span> {row.title || t('Untitled')}</span> },
    { key: 'who', label: t('Who does it'), interactive: true, cellTitle: (row) => t(SLICE_CHOICE_TEXT[row.chosenBy] ?? ''), render: (row) => (
      <><EmployeeRef name={row.employeeName} id={row.employeeId} duty={row.duty} empty={t('Nobody yet')} />{row.chosenBy !== 'Planner' && <div className="text-dim">{t(SLICE_CHOICE_TEXT[row.chosenBy] ?? '')}</div>}</>
    ) },
    { key: 'fit', label: t('Fit'), required: true, interactive: true, render: (row) => <FitMark slice={row} open={isOpen(row)} controls={`${id}-${row.slice}`} onToggle={() => setToggled((current) => ({ ...current, [row.slice]: !isOpen(row) }))} /> },
    { key: 'captain', label: t('On what'), headerTitle: t('The captain the slice may run on, and its lowest tier.'), render: (row) => (
      <>{row.captainTarget ? describeCaptainTarget(row.captainTarget, t, { captainName }) : t('Any captain of the employee')}<div className="text-dim">{row.tier ? `${t('{{tier}} tier', { tier: t(row.tier) })}${row.tierFromEnvelope ? `, ${t('the lowest that fits')}` : ''}` : t('Any tier')}</div></>
    ) },
    { key: 'size', label: t('Expected size'), render: (row) => sizeWords(row.estimate, t, readableNumber) || <span className="text-dim">{t('No estimate')}</span> },
    { key: 'verifier', label: t('Who checks it'), render: (row) => row.verifier ?? <span className="text-dim">{t('The pipeline\'s own check')}</span> },
    ...(onChange ? [{
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row: SliceFit) => <button type="button" className="btn btn-sm" onClick={() => onChange(row)} aria-label={t('Change who does slice {{slice}}', { slice: row.slice })}>{t('Change...')}</button>,
    }] : []),
  ];

  return (
    <>
      <p role="status" className={summary.tone === 'failed' ? 'alert alert-error' : summary.tone === 'warning' ? 'alert alert-warning' : 'alert alert-success'}>{summary.text}</p>
      {(findings.length > 0 || report.contractErrors.length > 0) && (
        <ul className="plan-findings">
          {findings.map((finding) => <li key={`${finding.field}-${finding.code}`}>{finding.slice > 0 && <strong>{t('Slice {{slice}}', { slice: finding.slice })}: </strong>}{finding.message}</li>)}
          {report.contractErrors.map((message) => <li key={message}>{message}</li>)}
        </ul>
      )}
      <DataTable tableKey="plan-slices" columns={columns} rows={report.slices} rowKey={(row) => String(row.slice)} ariaLabel={t('Slices of the plan')} emptyMessage={t('The plan has no slices.')}
        renderRowDetail={(row, colSpan) => (isOpen(row) ? (
          <tr className="plan-slice-why"><td colSpan={colSpan} id={`${id}-${row.slice}`}>{fitSentences(row, t, readableNumber).map((sentence) => <p key={sentence}>{sentence}</p>)}</td></tr>
        ) : null)} />
    </>
  );
}
