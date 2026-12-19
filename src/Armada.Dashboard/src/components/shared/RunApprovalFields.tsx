import type { RunApprovalOptions } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';

const DEFAULT_RUN_APPROVALS: RunApprovalOptions = { approveAll: false, timeoutSeconds: 600, timeoutDecision: 'Deny' };

/** Whether the choices of a run can be sent. Null leaves approvals to the server's rules. */
export function runApprovalsValid(value: RunApprovalOptions | null): boolean {
  return value === null || (Number.isInteger(value.timeoutSeconds) && value.timeoutSeconds >= 10 && value.timeoutSeconds <= 3600);
}

/**
 * Approval choices apply to this run and never modify a saved captain or pipeline. Null is the normal case: nobody chose a
 * limit, so a request waits by the server's rules and its work is kept. A limit ends the work when nobody answers in time.
 */
export default function RunApprovalFields({ value, onChange, disabled = false }: {
  value: RunApprovalOptions | null; onChange: (value: RunApprovalOptions | null) => void; disabled?: boolean;
}) {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const canApproveAutomatically = isAdmin || isTenantAdmin;
  return <fieldset className="endpoint-auth-section run-approval-fields" disabled={disabled}>
    <legend>{t('Approvals for this run')}</legend>
    <label className="checkbox-row">
      <input type="checkbox" checked={value?.approveAll ?? false} disabled={!canApproveAutomatically} onChange={e => onChange(e.target.checked ? { ...DEFAULT_RUN_APPROVALS, approveAll: true } : null)} />
      <span>{t('Approve all')}</span>
    </label>
    <p className="text-dim">{t('Run tools and continue past human mission reviews without asking. Automated checks, endpoint restrictions, and merge/deployment policies still apply.')}</p>
    {!canApproveAutomatically && <p className="text-dim">{t('Automatic approval requires an administrator.')}</p>}
    {!value?.approveAll && <label className="checkbox-row">
      <input type="checkbox" checked={value !== null} onChange={e => onChange(e.target.checked ? { ...DEFAULT_RUN_APPROVALS } : null)} />
      <span>{t('Limit how long an approval may wait')}</span>
    </label>}
    {value === null && <p className="text-dim">{t('Without a limit a request waits for you, and its work is kept.')}</p>}
    {value && !value.approveAll && <div className="detail-form-grid">
      <label>{t('Approval timeout (seconds)')}
        <input type="number" required min={10} max={3600} step={1} value={value.timeoutSeconds} onChange={e => onChange({ ...value, timeoutSeconds: Number(e.target.value) })} />
      </label>
      <label>{t('Default answer on timeout')}
        <select value={value.timeoutDecision} onChange={e => onChange({ ...value, timeoutDecision: e.target.value as 'Deny' | 'Approve' })}>
          <option value="Deny">{t('Deny')}</option>
          {canApproveAutomatically && <option value="Approve">{t('Approve')}</option>}
        </select>
      </label>
    </div>}
    {value && !value.approveAll && value.timeoutDecision === 'Deny' && <p className="text-dim">{t('A review that nobody answers in time is denied, and the work ends there.')}</p>}
  </fieldset>;
}
