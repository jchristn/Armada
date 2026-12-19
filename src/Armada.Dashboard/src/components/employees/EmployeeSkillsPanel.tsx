import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, getEmployeeSkills, listSkills, setEmployeeSkills } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { EmployeeSkills, Skill } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import DialogShell from '../shared/DialogShell';
import { ErrorState } from '../shared/StateBlocks';

function SkillList({ skills, empty }: { skills: readonly Skill[]; empty: string }) {
  if (skills.length === 0) return <p className="text-dim">{empty}</p>;
  return (
    <ul className="employee-skill-list">
      {skills.map((skill) => <li key={skill.id}><Link to={`/skills/${encodeURIComponent(skill.id)}`}>{skill.name}</Link>{skill.description && <span className="text-dim"> {skill.description}</span>}</li>)}
    </ul>
  );
}

/**
 * The skills an employee works with: those attached to it, which a revision keeps, and those whose reach (the tenant, a
 * subtree) takes them to it. Both reach its prompt.
 */
export default function EmployeeSkillsPanel({ employeeId, canChange }: { employeeId: string; canChange: boolean }) {
  const { t } = useLocale();
  const [skills, setSkills] = useState<EmployeeSkills | null>(null);
  const [error, setError] = useState('');
  const [editing, setEditing] = useState(false);
  const [all, setAll] = useState<Skill[] | null>(null);
  const [chosen, setChosen] = useState<ReadonlySet<string>>(new Set());
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState('');

  const load = useCallback(async () => {
    try {
      setError('');
      setSkills(await getEmployeeSkills(employeeId));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The skills could not be read.')));
    }
  }, [employeeId, t]);
  useEffect(() => { void load(); }, [load]);

  function edit() {
    setChosen(new Set(skills?.attached.map((skill) => skill.id) ?? []));
    setSaveError('');
    setEditing(true);
    listAll(listSkills).then((page) => setAll(page.objects.filter((skill) => skill.active))).catch((err: unknown) => setSaveError(apiErrorMessage(err, t('The skills could not be read.'))));
  }

  function toggle(id: string) {
    const next = new Set(chosen);
    if (!next.delete(id)) next.add(id);
    setChosen(next);
  }

  async function save() {
    try {
      setSaving(true);
      setSkills(await setEmployeeSkills(employeeId, [...chosen]));
      setEditing(false);
    } catch (err: unknown) {
      setSaveError(apiErrorMessage(err, t('The skills could not be saved.')));
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="card employee-skills" aria-labelledby={`skills-${employeeId}`}>
      <div className="authority-sections-head">
        <h3 id={`skills-${employeeId}`}>{t('Skills')}</h3>
        {canChange && skills && <button type="button" className="btn btn-sm" onClick={edit} title={t('Choose the skills attached to this employee.')}>{t('Change skills')}</button>}
      </div>
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {skills && (
        <>
          <h4>{t('Attached')}</h4>
          <SkillList skills={skills.attached} empty={t('None attached.')} />
          <h4>{t('Reaching it')}</h4>
          <SkillList skills={skills.reaching} empty={t('No other skill reaches it.')} />
        </>
      )}
      {editing && (
        <DialogShell open title={t('Skills')} onClose={() => setEditing(false)} dismissible={!saving}
          subtitle={t('A skill is a piece of know-how placed in the prompt. Attaching one writes a revision.')}
          footer={(
            <>
              <button type="button" className="btn" onClick={() => setEditing(false)} disabled={saving}>{t('Cancel')}</button>
              <button type="button" className="btn btn-primary" onClick={() => void save()} disabled={saving || !all?.length}>{saving ? t('Saving...') : t('Save')}</button>
            </>
          )}>
          {saveError && <div className="alert alert-error" role="alert">{saveError}</div>}
          <fieldset className="employee-skill-choices">
            <legend className="sr-only">{t('Skills')}</legend>
            {!all && !saveError && <p className="text-dim">{t('Loading...')}</p>}
            {all?.length === 0 && <p className="text-dim">{t('There are no skills yet.')} <Link to="/configuration?tab=skills">{t('Open Skills')}</Link></p>}
            {all?.map((skill) => (
              <label key={skill.id} className="checkbox-row">
                <input type="checkbox" checked={chosen.has(skill.id)} onChange={() => toggle(skill.id)} disabled={saving} /> {skill.name}
                {skill.description && <span className="text-dim"> {skill.description}</span>}
              </label>
            ))}
          </fieldset>
        </DialogShell>
      )}
    </section>
  );
}
