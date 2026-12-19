import { useCallback, useEffect, useRef, useState } from 'react';
import { ApiError, apiErrorMessage, getPlanFit } from 'armada-ai-client';
import type { Captain, Employee, Mission, PlanFitReport, SliceFit } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { listWorkingEmployees } from '../../lib/employees';
import { planCanChange } from '../../lib/planReview';
import { fitWord } from '../../lib/sliceFitWords';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import PlanSlices from './PlanSlices';
import SliceTargetDialog from './SliceTargetDialog';

interface PlanReviewPanelProps {
  /** A mission with the duty Plan. */
  mission: Pick<Mission, 'id' | 'status' | 'vesselId' | 'lastUpdateUtc'>;
  captains: readonly Captain[];
}

/** The plan a Plan stage wrote, as a table of slices. While it waits for review an administrator can give a slice to another employee. */
export default function PlanReviewPanel({ mission, captains }: PlanReviewPanelProps) {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const [report, setReport] = useState<PlanFitReport | null>(null);
  const [waiting, setWaiting] = useState(false);
  const [error, setError] = useState('');
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [changing, setChanging] = useState<SliceFit | null>(null);
  const latest = useRef(0);
  const open = planCanChange(mission.status);
  const canChange = open && (isAdmin || isTenantAdmin);

  const load = useCallback(async () => {
    const request = ++latest.current;
    try {
      const read = await getPlanFit(mission.id);
      if (request !== latest.current) return;
      setReport(read);
      setWaiting(false);
      setError('');
    } catch (err: unknown) {
      if (request !== latest.current) return;
      // 409: the stage has not submitted a plan, or never will.
      if (err instanceof ApiError && err.status === 409) { setReport(null); setWaiting(true); setError(''); } else setError(apiErrorMessage(err, t('The plan could not be read.')));
    }
  }, [mission.id, t]);
  useEffect(() => { setReport(null); }, [mission.id]);
  useEffect(() => { void load(); }, [load, mission.status, mission.lastUpdateUtc]);
  useLiveRefresh(['plan.', 'employee.'], () => void load());
  useEffect(() => { if (canChange) listWorkingEmployees().then(setEmployees).catch(() => undefined); }, [canChange]);

  function saved(next: PlanFitReport, changed: SliceFit) {
    latest.current += 1;
    setChanging(null);
    setReport(next);
    const after = next.slices.find((slice) => slice.slice === changed.slice);
    pushToast(!next.fits ? 'warning' : 'success', t('Slice {{slice}} is changed. Fit: {{fit}}.', { slice: changed.slice, fit: t(fitWord(after?.result).text) }));
  }

  return (
    <section className="card plan-card" aria-labelledby="plan-review">
      <h3 id="plan-review">{t('The plan')}</h3>
      {open && !waiting && <p className="text-dim">{canChange ? t('One row for each slice. Nothing starts until the plan is approved, so you can still give a slice to somebody else.') : t('One row for each slice. An administrator can give a slice to somebody else before it starts.')}</p>}
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {report ? <PlanSlices report={report} captainName={(captainId) => captains.find((captain) => captain.id === captainId)?.name} onChange={canChange ? setChanging : undefined} />
        : waiting ? <p className="text-dim">{open ? t('This stage handed in no plan that Armada could accept. Choose More Work Required and say what is missing, or deny it.') : t('There is no plan yet. It appears here when this stage submits one.')}</p> : !error && <LoadingState />}
      {changing && <SliceTargetDialog planId={mission.id} slice={changing} employees={employees} vesselId={mission.vesselId} onClose={() => setChanging(null)} onSaved={(next) => saved(next, changing)} />}
    </section>
  );
}
