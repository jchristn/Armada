import { useState, type FormEvent } from 'react';
import { apiErrorMessage, setSliceTarget } from 'armada-ai-client';
import type { CaptainTier, Employee, PlanFitReport, SliceFit } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { buildCaptainTarget, targetDraftError, targetDraftFromTarget } from '../../lib/captainTarget';
import { TIERS } from '../../lib/modelProfiles';
import { readableNumber, sliceCandidates } from '../../lib/planReview';
import { fitSentences, fitWord } from '../../lib/sliceFitWords';
import { dutyName } from '../../lib/duties';
import CaptainTargetPicker from '../targets/CaptainTargetPicker';
import DialogShell from '../shared/DialogShell';

interface SliceTargetDialogProps {
  planId: string;
  slice: SliceFit;
  employees: readonly Employee[];
  vesselId?: string | null;
  onClose: () => void;
  onSaved: (report: PlanFitReport) => void;
}

/** Give a slice to another employee, captain or tier before its plan is dispatched. The fit is checked again on saving. */
export default function SliceTargetDialog({ planId, slice, employees, vesselId, onClose, onSaved }: SliceTargetDialogProps) {
  const { t } = useLocale();
  const candidates = sliceCandidates(slice, employees);
  const [employeeId, setEmployeeId] = useState(slice.employeeId ?? '');
  const [tier, setTier] = useState<CaptainTier | ''>(slice.tierFromEnvelope ? '' : slice.tier ?? '');
  const [target, setTarget] = useState(targetDraftFromTarget(slice.captainTarget));
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [tried, setTried] = useState(false);
  const [error, setError] = useState('');
  const employee = candidates.find((candidate) => candidate.id === employeeId);
  const captainTarget = buildCaptainTarget(target);
  // What is left out of the request stays as the plan has it, so a captain the plan names can be replaced and not taken away.
  const clearsCaptain = !!slice.captainTarget && !captainTarget;
  const checksItself = !!employee && !!slice.verifier && [employee.id, employee.name, employee.handle].includes(slice.verifier);
  const ready = (!!employeeId || !!tier || !!captainTarget) && !clearsCaptain;

  async function submit(event: FormEvent) {
    event.preventDefault();
    setTried(true);
    if (!ready || targetDraftError(target)) return;
    try {
      setBusy(true);
      setError('');
      onSaved(await setSliceTarget(planId, slice.slice, { employee: employeeId || null, captainTarget, tier: tier || null, reason: reason.trim() || null }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The slice could not be changed.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={t('Who does slice {{slice}}?', { slice: slice.slice })} subtitle={slice.title ?? undefined} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="slice-target-form" className="btn btn-primary" disabled={!ready || busy}>{busy ? t('Checking the fit...') : t('Save and check the fit')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="plan-slice-now"><strong>{t(fitWord(slice.result).text)}</strong>{fitSentences(slice, t, readableNumber).map((sentence) => <p key={sentence}>{sentence}</p>)}</div>
      <form id="slice-target-form" className="form-stack" onSubmit={(event) => void submit(event)}>
        <label className="form-field">
          <span>{t('Employee')}</span>
          <select value={employeeId} onChange={(event) => setEmployeeId(event.target.value)} disabled={busy} aria-describedby="slice-employee-help">
            {!slice.employeeId && <option value="">{t('Let Armada choose')}</option>}
            {slice.employeeId && !candidates.some((candidate) => candidate.id === slice.employeeId) && <option value={slice.employeeId}>{slice.employeeName ?? slice.employeeId}</option>}
            {candidates.map((candidate) => <option key={candidate.id} value={candidate.id}>{candidate.title ? `${candidate.name} (${candidate.title})` : candidate.name}</option>)}
          </select>
          <span id="slice-employee-help" className="text-dim">{candidates.length === 0 ? t('No employee has the duty {{duty}}. Give it to one on its page first.', { duty: dutyName(slice.duty, t) }) : t('Only employees with the duty {{duty}} can do this slice.', { duty: dutyName(slice.duty, t) })}</span>
        </label>
        {checksItself && <p className="alert alert-warning" role="status">{t('{{name}} checks this slice too, and nobody may check their own work. Choose somebody else.', { name: employee?.name ?? '' })}</p>}
        <label className="form-field">
          <span>{t('Lowest captain tier')}</span>
          <select value={tier} onChange={(event) => setTier(event.target.value as CaptainTier | '')} disabled={busy}>
            {(!slice.tier || slice.tierFromEnvelope) && <option value="">{t('The lowest tier that fits')}</option>}
            {TIERS.map((option) => <option key={option} value={option}>{t(option)}</option>)}
          </select>
        </label>
        <div className="form-group"><CaptainTargetPicker idPrefix="slice-target" compact label={t('Captain')} value={target} onChange={setTarget} employee={employee?.name} vesselId={vesselId ?? undefined} disabled={busy} showValidation={tried} />{clearsCaptain && <p className="text-dim" role="status">{t('The plan names a captain for this slice. Choose another one; it cannot be left open.')}</p>}</div>
        <label className="form-field"><span>{t('Why (optional)')}</span><input type="text" value={reason} onChange={(event) => setReason(event.target.value)} disabled={busy} maxLength={500} /></label>
      </form>
    </DialogShell>
  );
}
