import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, getPromptTemplate, resetPromptTemplate, updatePromptTemplate } from 'armada-ai-client';
import type { PromptTemplate } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import ConfirmDialog from '../shared/ConfirmDialog';
import ErrorModal from '../shared/ErrorModal';

const DESCRIPTION_TIP = 'Optional note on what this prompt template is for. Shown in template lists; it is not sent to the captain.';
const CONTENT_TIP = 'The instruction text sent to the captain for this role. Placeholders such as {MissionTitle} are filled in per mission. Saving changes the template for every employee that uses it.';
const BUILT_IN_TIP = 'Ships with Armada. It cannot be deleted, and Reset to Default restores its original text.';

/** The instructions of an employee: the prompt template it names, editable in place. */
export default function EmployeePromptCard({ templateName }: { templateName: string }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [template, setTemplate] = useState<PromptTemplate | null>(null);
  const [description, setDescription] = useState('');
  const [content, setContent] = useState('');
  const [dirty, setDirty] = useState(false);
  const [saving, setSaving] = useState(false);
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [error, setError] = useState('');
  const [confirmReset, setConfirmReset] = useState(false);

  const show = useCallback((next: PromptTemplate | null) => {
    setTemplate(next);
    setDescription(next?.description ?? '');
    setContent(next?.content ?? '');
    setDirty(false);
  }, []);

  useEffect(() => {
    let cancelled = false;
    setLoadError('');
    if (!templateName) { show(null); return; }
    setLoading(true);
    getPromptTemplate(templateName)
      .then((found) => { if (!cancelled) show(found); })
      .catch((err: unknown) => {
        if (cancelled) return;
        show(null);
        setLoadError(apiErrorMessage(err, t('Failed to load backing prompt template.')));
      })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [show, t, templateName]);

  async function handleSave() {
    if (!template) return;
    try {
      setSaving(true);
      const saved = await updatePromptTemplate(template.name, { content, description: description.trim() || undefined });
      show(saved);
      pushToast('success', t('Prompt template "{{name}}" saved.', { name: saved.name }));
    } catch (err) {
      setError(apiErrorMessage(err, t('Prompt save failed.')));
    } finally {
      setSaving(false);
    }
  }

  async function handleReset() {
    setConfirmReset(false);
    if (!template) return;
    try {
      const reset = await resetPromptTemplate(template.name);
      show(reset);
      pushToast('success', t('Prompt template "{{name}}" reset to default.', { name: reset.name }));
    } catch (err) {
      setError(apiErrorMessage(err, t('Prompt reset failed.')));
    }
  }

  return (
    <div className="card detail-section employee-prompt-card">
      <ErrorModal error={error} onClose={() => setError('')} />
      <ConfirmDialog open={confirmReset} title={t('Reset Backing Prompt')}
        message={t('Reset prompt template "{{name}}" to its built-in default content? Your customizations will be lost.', { name: template?.name ?? '' })}
        onConfirm={() => void handleReset()} onCancel={() => setConfirmReset(false)} />
      <div className="detail-section-header">
        <div>
          <h3>{t('Backing Prompt')}</h3>
          <p className="text-dim backlog-section-note">{t('The instructions Armada sends when this employee gets a mission. They live in a prompt template, so a change here reaches every employee that uses the template.')}</p>
        </div>
        <div className="inline-actions">
          {template && <span className={`tag ${template.category.toLowerCase()}`} title={t('Template category: the part of Armada that uses this template, such as employee, mission, commit or landing.')}>{t(template.category)}</span>}
          {template?.isBuiltIn && <span className="tag built-in" title={t(BUILT_IN_TIP)}>{t('Built-in')}</span>}
        </div>
      </div>
      {loading && !template ? <p className="text-dim">{t('Loading backing prompt...')}</p>
        : !template ? <p className="text-dim">{loadError || t('No prompt template is linked to this employee.')}</p>
          : (
            <>
              <div className="detail-form-grid">
                <div className="form-field detail-field-full">
                  <span title={t('Name of the backing prompt template. Click it to open the template\'s own page.')}>{t('Template Name')}</span>
                  <div><Link to={`/prompt-templates/${encodeURIComponent(template.name)}`}>{template.name}</Link></div>
                </div>
                <label className="form-field detail-field-full" title={t(DESCRIPTION_TIP)}>
                  <span>{t('Template Description')}</span>
                  <input value={description} onChange={(e) => { setDescription(e.target.value); setDirty(true); }} placeholder={t('Optional prompt template description...')} />
                </label>
                <label className="form-field detail-field-full" title={t(CONTENT_TIP)}>
                  <span>{t('Prompt Content')} <span className="text-dim">({t('{{count}} characters', { count: content.length.toLocaleString() })})</span></span>
                  <textarea className="employee-prompt-text" aria-label={t('Prompt Content')} rows={18} value={content} onChange={(e) => { setContent(e.target.value); setDirty(true); }} spellCheck={false} />
                </label>
                {dirty && <p className="text-dim" role="status">{t('Unsaved prompt changes')}</p>}
              </div>
              <div className="detail-footer">
                <button type="button" className="btn btn-primary" disabled={saving || !dirty} onClick={() => void handleSave()} title={t('Save the template description and content. Missions started after saving use the new text; running missions keep theirs.')}>{saving ? t('Saving...') : t('Save Prompt')}</button>
                {template.isBuiltIn && <button type="button" className="btn" disabled={saving} onClick={() => setConfirmReset(true)} title={t('Replace this built-in template\'s text with the version that ships with Armada. Your edits are lost. You confirm first.')}>{t('Reset to Default')}</button>}
              </div>
            </>
          )}
    </div>
  );
}
