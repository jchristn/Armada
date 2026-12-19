import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { apiErrorMessage, composePipeline, createPipeline, listPipelines, suggestPipelines } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, JudgeStrengthPolicy, Pipeline, PipelineComposition, PipelineSuggestions } from 'armada-ai-client/types/models';
import { DutySelect, EmployeeSelect } from '../components/employees/EmployeeSelect';
import JudgeStrengthField from '../components/pipelines/JudgeStrengthField';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { LoadingState } from '../components/shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { listWorkingEmployees } from '../lib/employees';
import type { DispatchPrefillState } from '../lib/dispatchRequest';
import { composerStage, composerStagesFrom, composeRequest, COMPOSITION_RULE_TEXT, moveStage, stageIndexOf, type ComposerStage } from '../lib/pipelineComposer';
import { withStageEmployee } from '../lib/pipelineStageTargets';
import '../components/pipelines/Composer.css';

const CHECK_DELAY_MS = 350;

/** Put a pipeline together for one piece of work. The policy's objections appear beside the step they are about, while it is built. */
export default function PipelineCompose() {
  const { t } = useLocale();
  const navigate = useNavigate();
  const { pushToast } = useNotifications();
  const [employees, setEmployees] = useState<Employee[] | null>(null);
  const [pipelines, setPipelines] = useState<Pipeline[]>([]);
  const [stages, setStages] = useState<ComposerStage[]>(() => [composerStage()]);
  const [work, setWork] = useState('');
  const [judgeStrength, setJudgeStrength] = useState<JudgeStrengthPolicy>('Wait');
  const [checked, setChecked] = useState<PipelineComposition | null>(null);
  const [checking, setChecking] = useState(false);
  const [checkError, setCheckError] = useState('');
  const [suggested, setSuggested] = useState<PipelineSuggestions | null>(null);
  const [suggesting, setSuggesting] = useState(false);
  const [name, setName] = useState('');
  const [busy, setBusy] = useState<'use' | 'save' | null>(null);
  const [error, setError] = useState('');
  const latest = useRef(0);

  useEffect(() => {
    listWorkingEmployees().then(setEmployees).catch((err: unknown) => { setEmployees([]); setError(apiErrorMessage(err, t('The employees could not be read.'))); });
    listAll(listPipelines).then((page) => setPipelines(page.objects)).catch(() => undefined);
  }, [t]);

  const chosen = stages.filter((stage) => stage.employeeName.trim()).length;
  useEffect(() => {
    const request = ++latest.current;
    setChecked(null);
    setCheckError('');
    if (chosen === 0) { setChecking(false); return undefined; }
    setChecking(true);
    const timer = setTimeout(() => {
      composePipeline(composeRequest(stages, '', judgeStrength), true)
        .then((found) => { if (request === latest.current) setChecked(found); })
        .catch((err: unknown) => { if (request === latest.current) setCheckError(apiErrorMessage(err, t('The steps could not be checked.'))); })
        .finally(() => { if (request === latest.current) setChecking(false); });
    }, CHECK_DELAY_MS);
    return () => clearTimeout(timer);
  }, [stages, judgeStrength, chosen, t]);

  const change = (index: number, stage: ComposerStage) => setStages((current) => current.map((entry, at) => (at === index ? stage : entry)));
  const findings = (checked?.findings ?? []).map((finding) => ({ ...finding, index: stageIndexOf(stages, finding.stageOrder) }));
  const general = findings.filter((finding) => finding.index === null);
  const ready = !!checked?.valid && !checking && chosen === stages.length;

  async function suggest() {
    try {
      setSuggesting(true);
      setSuggested(await suggestPipelines({ title: work.trim().split('\n')[0].slice(0, 200), description: work.trim(), maxResults: 5 }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('No pipeline could be suggested.')));
    } finally {
      setSuggesting(false);
    }
  }

  async function use() {
    try {
      setBusy('use');
      const made = await composePipeline(composeRequest(stages, work, judgeStrength));
      if (!made.valid || !made.pipeline) { setChecked(made); setBusy(null); return; }
      const state: DispatchPrefillState = { composedPipeline: { id: made.pipeline.id, name: made.pipeline.name, stages: made.pipeline.stages }, prompt: work };
      navigate('/dispatch', { state });
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The pipeline could not be made.')));
      setBusy(null);
    }
  }

  async function save() {
    try {
      setBusy('save');
      const request = composeRequest(stages, work, judgeStrength);
      const saved = await createPipeline({ name: name.trim(), description: request.description ?? null, stages: request.stages, judgeStrength } as unknown as Partial<Pipeline>);
      pushToast('success', t('Pipeline "{{name}}" created.', { name: saved.name }));
      navigate(`/pipelines/${encodeURIComponent(saved.name)}`);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The pipeline could not be saved.')));
      setBusy(null);
    }
  }

  return (
    <div>
      <PageHeader breadcrumb={[{ label: t('Pipelines'), to: '/configuration?tab=pipelines' }, { label: t('Compose') }]} title={t('Put a pipeline together')}
        subtitle={t('Choose who does each step of one piece of work. Objections show beside the step while you build it.')} />
      <section className="card composer-card" aria-labelledby="composer-work">
        <h3 id="composer-work">{t('The work')}</h3>
        <label className="form-field"><span>{t('What needs doing (optional)')}</span><textarea rows={4} value={work} onChange={(event) => setWork(event.target.value)} /></label>
        <div className="form-actions"><button type="button" className="btn btn-sm" onClick={() => void suggest()} disabled={!work.trim() || suggesting} title={!work.trim() ? t('Describe the work first.') : undefined}>{suggesting ? t('Looking...') : t('Suggest a pipeline')}</button></div>
        {suggested && (suggested.suggestions.length === 0 ? <p className="text-dim" role="status">{t('There is no pipeline to suggest yet.')}</p> : (
          <ul className="composer-suggestions" aria-label={t('Suggested pipelines')}>
            {suggested.suggestions.map((suggestion) => {
              const pipeline = pipelines.find((entry) => entry.id === suggestion.pipelineId);
              return (
                <li key={suggestion.pipelineId}>
                  <strong>{suggestion.pipelineName}</strong>
                  <span className="text-dim" title={suggestion.reason}>{suggestion.similarVoyages > 0 ? t('{{completed}} of {{voyages}} similar pieces of work were completed.', { completed: suggestion.similarCompleted, voyages: suggestion.similarVoyages })
                    : suggestion.voyages > 0 ? t('{{completed}} of {{voyages}} pieces of other work were completed.', { completed: suggestion.completed, voyages: suggestion.voyages }) : t('It has no record yet.')}</span>
                  {pipeline && <button type="button" className="btn btn-sm" onClick={() => setStages(composerStagesFrom(pipeline))} aria-label={t('Start from {{name}}', { name: suggestion.pipelineName })}>{t('Start from it')}</button>}
                </li>
              );
            })}
          </ul>
        ))}
      </section>
      <section className="card composer-card" aria-labelledby="composer-steps">
        <h3 id="composer-steps">{t('Steps')}</h3>
        {employees === null ? <LoadingState /> : (
          <>
            <ol className="composer-steps">
              {stages.map((stage, index) => {
                const own = findings.filter((finding) => finding.index === index);
                const label = t('Step {{number}}', { number: index + 1 });
                return (
                  <li key={stage.key} className={`composer-step${own.length > 0 ? ' has-finding' : ''}`}>
                    <div className="composer-step-fields">
                      <strong>{index + 1}</strong>
                      <EmployeeSelect employees={employees} value={stage.employeeName} emptyLabel={t('Choose an employee')} aria-label={`${label}: ${t('Employee')}`} onChange={(value, employee) => change(index, withStageEmployee(stage, value, employee))} />
                      <DutySelect employee={employees.find((employee) => employee.id === stage.employeeId) ?? employees.find((employee) => employee.name === stage.employeeName)} value={stage.duty} aria-label={`${label}: ${t('Duty')}`} onChange={(duty) => change(index, { ...stage, duty })} />
                      <span className="composer-step-buttons">
                        <button type="button" className="btn btn-sm" disabled={index === 0} onClick={() => setStages(moveStage(stages, index, -1))} aria-label={t('Move step {{number}} up', { number: index + 1 })} title={t('Move up')}>&#8593;</button>
                        <button type="button" className="btn btn-sm" disabled={index === stages.length - 1} onClick={() => setStages(moveStage(stages, index, 1))} aria-label={t('Move step {{number}} down', { number: index + 1 })} title={t('Move down')}>&#8595;</button>
                        <button type="button" className="btn btn-sm" disabled={stages.length === 1} onClick={() => setStages(stages.filter((_, at) => at !== index))} aria-label={t('Remove step {{number}}', { number: index + 1 })}>{t('Remove')}</button>
                      </span>
                    </div>
                    <label className="checkbox-row"><input type="checkbox" checked={stage.requiresReview} onChange={(event) => change(index, { ...stage, requiresReview: event.target.checked })} /> {t('A person approves this step before the next one starts')}</label>
                    {own.length > 0 && <ul className="composer-findings">{own.map((finding) => <li key={finding.rule} title={finding.message}>{t(COMPOSITION_RULE_TEXT[finding.rule] ?? finding.message)}</li>)}</ul>}
                  </li>
                );
              })}
            </ol>
            <button type="button" className="btn btn-sm" onClick={() => setStages([...stages, composerStage()])}>{t('Add a step')}</button>
          </>
        )}
        <div className="form-group"><JudgeStrengthField value={judgeStrength} onChange={setJudgeStrength} /></div>
        <div role="status">
          {checkError ? <div className="alert alert-error">{checkError}</div> : chosen === 0 ? <p className="text-dim">{t('Choose an employee for the first step.')}</p>
            : checking || !checked ? <p className="text-dim">{t('Checking the steps...')}</p>
              : checked.valid ? <div className="alert alert-success">{chosen === stages.length ? t('Nothing speaks against this pipeline.') : t('Choose an employee for every step, or remove the empty ones.')}</div>
                : <div className="alert alert-warning">{t('{count, plural, one {# objection to fix before it can run.} other {# objections to fix before it can run.}}', { count: findings.length })}{general.length > 0 && <ul className="composer-findings">{general.map((finding) => <li key={finding.rule} title={finding.message}>{t(COMPOSITION_RULE_TEXT[finding.rule] ?? finding.message)}</li>)}</ul>}</div>}
        </div>
      </section>
      <section className="card composer-card" aria-labelledby="composer-done">
        <h3 id="composer-done">{t('When it is ready')}</h3>
        <div className="composer-use"><button type="button" className="btn btn-primary" onClick={() => void use()} disabled={!ready || busy !== null}>{busy === 'use' ? t('Saving...') : t('Use it in Dispatch')}</button><span className="text-dim"> {t('For this piece of work only.')}</span></div>
        <form className="form-stack" onSubmit={(event) => { event.preventDefault(); if (ready && name.trim()) void save(); }}>
          <label className="form-field"><span>{t('Or keep it for later under a name')}</span><input type="text" value={name} onChange={(event) => setName(event.target.value)} maxLength={120} /></label>
          <div><button type="submit" className="btn" disabled={!ready || !name.trim() || busy !== null}>{busy === 'save' ? t('Saving...') : t('Save to Pipelines')}</button></div>
        </form>
      </section>
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
