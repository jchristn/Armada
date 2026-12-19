import { useCallback, useEffect, useState } from 'react';
import { ApiError, apiErrorMessage, getEmployeeMcpTool, offerEmployeeMcpTool, withdrawEmployeeMcpTool } from 'armada-ai-client';
import type { Employee, EmployeeTool } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import ConfirmDialog from '../shared/ConfirmDialog';
import { ErrorState, LoadingState } from '../shared/StateBlocks';

/** Offer an employee as a tool on the Admiral's MCP server, so that a person's own coding session can ask it. */
export default function EmployeeToolSection({ employee, canChange }: { employee: Employee; canChange: boolean }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [tool, setTool] = useState<EmployeeTool | null | undefined>(undefined);
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [loadError, setLoadError] = useState('');
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const [withdrawing, setWithdrawing] = useState(false);

  const show = (read: EmployeeTool | null) => { setTool(read); setName(read?.toolName ?? ''); setDescription(read?.description ?? ''); };
  const load = useCallback(async () => {
    setLoadError('');
    try {
      show(await getEmployeeMcpTool(employee.id));
    } catch (err: unknown) {
      if (err instanceof ApiError && err.status === 404) show(null);
      else setLoadError(apiErrorMessage(err, t('The tool could not be read.')));
    }
  }, [employee.id, t]);
  useEffect(() => { void load(); }, [load]);

  async function run(act: () => Promise<EmployeeTool | null>, done: string) {
    try {
      setSaving(true);
      setError('');
      show(await act());
      pushToast('success', done);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The tool could not be changed.')));
    } finally {
      setSaving(false);
    }
  }

  // An employee that takes no questions cannot be a tool. One saved as a tool before can only be withdrawn.
  const answers = employee.runtimeKind === 'Remote' || employee.hasOffice || employee.duties.includes('Manage');
  if (!answers && !tool) return null;

  return (
    <section className="card" aria-labelledby="agent-tool">
      <h3 id="agent-tool">{t('As a tool for your own sessions')}</h3>
      {loadError ? <ErrorState message={loadError} onRetry={() => void load()} /> : tool === undefined ? <LoadingState /> : (
        <>
          <p>{!answers
            ? t('This employee takes no questions, so sessions do not see the tool {{tool}}.', { tool: tool?.toolName ?? '' })
            : tool ? t('Offered as {{tool}}. People of your tenant who may see this employee can ask it from Claude Code, Codex or another MCP client signed in to Armada.', { tool: tool.toolName })
            : t('Not offered. When it is, people of your tenant can ask it from Claude Code, Codex or another MCP client signed in to Armada. Nobody outside the tenant can.')}</p>
          {error && <div className="alert alert-error" role="alert">{error}</div>}
          {canChange && (
            <div className="form-stack">
              {answers && <div className="form-grid-2">
                <label className="form-field"><span>{t('Tool name (optional)')}</span><input type="text" value={name} placeholder={`employee_${employee.handle ?? ''}`} onChange={(event) => setName(event.target.value)} disabled={saving} /></label>
                <label className="form-field"><span>{t('When to use it (optional)')}</span><input type="text" value={description} onChange={(event) => setDescription(event.target.value)} disabled={saving} /></label>
              </div>}
              <div className="form-actions">
                {answers && <button type="button" className="btn btn-primary" disabled={saving} onClick={() => void run(() => offerEmployeeMcpTool(employee.id, { toolName: name.trim() || null, description: description.trim() || null }), t('The tool is offered.'))}>{tool ? t('Save') : t('Offer as a tool')}</button>}
                {tool && <button type="button" className="btn" disabled={saving} onClick={() => setWithdrawing(true)}>{t('Stop offering')}</button>}
              </div>
            </div>
          )}
        </>
      )}
      <ConfirmDialog open={withdrawing} title={t('Stop offering the tool?')} message={t('Sessions that use {{tool}} can no longer ask this employee.', { tool: tool?.toolName ?? '' })} confirmLabel={t('Stop offering')} danger
        onCancel={() => setWithdrawing(false)} onConfirm={() => { setWithdrawing(false); void run(async () => { await withdrawEmployeeMcpTool(employee.id); return null; }, t('The tool is no longer offered.')); }} />
    </section>
  );
}
