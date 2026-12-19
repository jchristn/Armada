import { useCallback, useEffect, useState } from 'react';
import { apiErrorMessage, getAgentCard, updateAgentCard } from 'armada-ai-client';
import type { AgentCardDetail, Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { AGENT_CARD_EXPOSURE_TEXT, AGENT_CARD_LINT_TEXT, agentCardForm, agentCardJson, agentCardOverrides, type AgentCardForm, type AgentCardSkillForm } from '../../lib/agentCard';
import EmployeeToolSection from '../a2a/EmployeeToolSection';
import ExposurePanel from '../a2a/ExposurePanel';
import CopyButton from '../shared/CopyButton';
import { ErrorState, LoadingState } from '../shared/StateBlocks';

/**
 * The Agent Card group of an employee: the card Armada generates from its active revision, what a person or its manager
 * wrote over it, the lint, and the card as JSON. Above it: who can reach the employee from outside, and a message to try
 * it with.
 */
export default function AgentCardTab({ employee, canChange, canExpose = false, onEmployee }: { employee: Employee; canChange: boolean; canExpose?: boolean; onEmployee?: (employee: Employee) => void }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [detail, setDetail] = useState<AgentCardDetail | null>(null);
  const [form, setForm] = useState<AgentCardForm | null>(null);
  const [error, setError] = useState('');
  const [saveError, setSaveError] = useState('');
  const [saving, setSaving] = useState(false);

  const show = (read: AgentCardDetail) => {
    setDetail(read);
    setForm(agentCardForm(read.overrides, read.card));
  };
  const load = useCallback(async () => {
    try {
      setError('');
      show(await getAgentCard(employee.id));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The Agent Card could not be read.')));
    }
  }, [employee.id, t]);
  useEffect(() => { void load(); }, [load, employee.currentRevisionId]);

  async function save(restore: boolean) {
    if (!form) return;
    try {
      setSaving(true);
      setSaveError('');
      show(await updateAgentCard(employee.id, restore ? {} : agentCardOverrides(form)));
      pushToast('success', restore ? t('The generated card is back.') : t('Agent Card saved.'));
    } catch (err: unknown) {
      setSaveError(apiErrorMessage(err, t('The Agent Card could not be saved.')));
    } finally {
      setSaving(false);
    }
  }

  if (error) return <ErrorState message={error} onRetry={() => void load()} />;
  if (!detail || !form) return <LoadingState />;
  const set = (patch: Partial<AgentCardForm>) => setForm({ ...form, ...patch });
  const setSkill = (id: string, patch: Partial<AgentCardSkillForm>) => setForm({ ...form, skills: { ...form.skills, [id]: { ...form.skills[id], ...patch } } });
  const field = (key: keyof Omit<AgentCardForm, 'skills'>, label: string, placeholder?: string) => (
    <label className="form-field" key={key}>
      <span>{label}</span>
      <input type="text" value={form[key]} placeholder={placeholder} onChange={(event) => set({ [key]: event.target.value })} disabled={!canChange || saving} />
    </label>
  );

  return (
    <div className="agent-card-tab">
      <ExposurePanel employee={employee} canChange={canExpose} address={detail.card.supportedInterfaces[0]?.url} onChanged={(saved) => { onEmployee?.(saved); void load(); }} />
      <EmployeeToolSection employee={employee} canChange={canExpose} />
      <p className="text-dim section-intro">
        {t('Generated from revision {{number}}. Handle {{handle}}. Who may fetch it from outside: {{exposure}}.', { number: detail.revisionNumber ?? '-', handle: detail.handle, exposure: t(AGENT_CARD_EXPOSURE_TEXT[detail.exposure] ?? detail.exposure) })}
        {' '}{t('An empty field keeps the generated value.')}
      </p>
      <section className="card" aria-labelledby="agent-card-lint">
        <h3 id="agent-card-lint">{t('What to improve')}</h3>
        <p>{detail.lint.passed ? t('The card passes.') : t('The card needs work.')} <span className="text-dim">{t('{{size}} of {{limit}} bytes.', { size: detail.lint.sizeBytes, limit: detail.lint.limitBytes })}</span></p>
        {detail.lint.findings.length > 0 && (
          <ul className="agent-card-findings">
            {detail.lint.findings.map((finding, index) => <li key={`${finding.code}-${index}`}>{t(AGENT_CARD_LINT_TEXT[finding.code] ?? finding.code)}{finding.field && <code> {finding.field}</code>} <span className="text-dim">{finding.message}</span></li>)}
          </ul>
        )}
      </section>
      <section className="card" aria-labelledby="agent-card-overrides">
        <h3 id="agent-card-overrides">{t('What you write over it')}</h3>
        {saveError && <div className="alert alert-error" role="alert">{saveError}</div>}
        <div className="form-stack">
          <label className="form-field">
            <span>{t('Description')}</span>
            <textarea rows={3} value={form.description} placeholder={detail.card.description} onChange={(event) => set({ description: event.target.value })} disabled={!canChange || saving} />
          </label>
          <div className="form-grid-2">
            {field('documentationUrl', t('Documentation address'))}
            {field('iconUrl', t('Icon address'))}
            {field('providerOrganization', t('Provider'))}
            {field('providerUrl', t('Provider address'))}
            {field('inputModes', t('Input types'), detail.card.defaultInputModes.join(', '))}
            {field('outputModes', t('Output types'), detail.card.defaultOutputModes.join(', '))}
          </div>
          <h4>{t('Skills on the card')}</h4>
          {detail.card.skills.length === 0 && <p className="text-dim">{t('The card lists no skills.')}</p>}
          {detail.card.skills.map((skill) => {
            const row = form.skills[skill.id];
            return (
              <fieldset key={skill.id} className="agent-card-skill form-stack">
                <legend><code>{skill.id}</code> {skill.name}</legend>
                <div className="form-grid-2">
                  <label className="form-field"><span>{t('Name')}</span><input type="text" value={row.name} placeholder={skill.name} onChange={(event) => setSkill(skill.id, { name: event.target.value })} disabled={!canChange || saving} /></label>
                  <label className="form-field"><span>{t('Description')}</span><input type="text" value={row.description} placeholder={skill.description} onChange={(event) => setSkill(skill.id, { description: event.target.value })} disabled={!canChange || saving} /></label>
                </div>
                <label className="form-field"><span>{t('Examples, one per line')}</span><textarea rows={2} value={row.examples} placeholder={(skill.examples ?? []).join('\n')} onChange={(event) => setSkill(skill.id, { examples: event.target.value })} disabled={!canChange || saving} /></label>
                <label className="checkbox-row"><input type="checkbox" checked={row.hidden} onChange={(event) => setSkill(skill.id, { hidden: event.target.checked })} disabled={!canChange || saving} /> {t('Leave this skill off the card')}</label>
              </fieldset>
            );
          })}
        </div>
        {canChange && (
          <div className="form-actions">
            <button type="button" className="btn btn-primary" onClick={() => void save(false)} disabled={saving}>{saving ? t('Saving...') : t('Save')}</button>
            <button type="button" className="btn" onClick={() => void save(true)} disabled={saving} title={t('Remove every override and publish the card as Armada generates it.')}>{t('Restore the generated card')}</button>
          </div>
        )}
      </section>
      <section className="card" aria-labelledby="agent-card-json">
        <div className="authority-sections-head">
          <h3 id="agent-card-json">{t('The card as JSON')}</h3>
          <CopyButton text={agentCardJson(detail.card)} title={t('Copy the card to the clipboard.')} />
        </div>
        <pre className="manifest-text" tabIndex={0} aria-label={t('The card as JSON')}>{agentCardJson(detail.card)}</pre>
      </section>
    </div>
  );
}
