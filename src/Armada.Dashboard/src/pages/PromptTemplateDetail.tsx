import { useState, useEffect, useRef, useCallback } from 'react';
import { useNotifications } from '../context/NotificationContext';
import { useParams, useNavigate } from 'react-router-dom';
import { createPromptTemplate, getPromptTemplate, updatePromptTemplate, resetPromptTemplate } from 'armada-ai-client';
import { PROMPT_TEMPLATE_CATEGORIES, PROMPT_TEMPLATE_PARAMETER_GROUPS } from '../lib/configuration';
import type { PromptTemplate } from 'armada-ai-client/types/models';
import ActionMenu from '../components/shared/ActionMenu';
import PageHeader from '../components/shared/PageHeader';
import JsonViewer from '../components/shared/JsonViewer';
import StatusBadge from '../components/shared/StatusBadge';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import CopyButton from '../components/shared/CopyButton';
import ErrorModal from '../components/shared/ErrorModal';
import { useLocale } from '../context/LocaleContext';
import { useAuth } from '../context/AuthContext';
import { canEdit as canEditScoped, type ScopeViewer } from '../lib/scoping';
import { buildPromptTemplateDuplicatePayload } from '../lib/duplicates';

const PARAMETER_GROUPS = PROMPT_TEMPLATE_PARAMETER_GROUPS;
const PROMPT_TEMPLATE_CATEGORY_OPTIONS = PROMPT_TEMPLATE_CATEGORIES;

const TEMPLATE_NAME_TIP = 'Unique name Armada looks the template up by, in dotted form, for example employee.reviewer or mission.rules.custom. An employee or setting must name it for it to be used. Required.';
const TEMPLATE_CATEGORY_TIP = 'Group the template belongs to, for example mission, employee, commit or landing. Pick a suggestion or type your own; it is used for filtering. Required.';
const TEMPLATE_DESCRIPTION_TIP = 'Optional note on what this template is for, shown in the template list. It is not sent to the captain.';
const TEMPLATE_CONTENT_TIP = 'The prompt text. Placeholders in braces, such as {MissionTitle}, are filled in when the prompt is built; click one on the right to insert it. Required.';

export default function PromptTemplateDetail() {
  const { t, formatDateTime } = useLocale();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const viewer: ScopeViewer = { isAdmin, isTenantAdmin, tenantId: user?.user?.tenantId, userId: user?.user?.id };
  const { name } = useParams<{ name?: string }>();
  const navigate = useNavigate();
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const createMode = !name;

  const [template, setTemplate] = useState<PromptTemplate | null>(null);
  const canEditThis = createMode ? true : (template ? canEditScoped(viewer, template) : true);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const { pushToast } = useNotifications();

  // Editable fields
  const [templateName, setTemplateName] = useState('');
  const [category, setCategory] = useState('mission');
  const [content, setContent] = useState('');
  const [description, setDescription] = useState('');
  const [dirty, setDirty] = useState(false);

  // JSON viewer
  const [jsonData, setJsonData] = useState<{ open: boolean; title: string; data: unknown }>({ open: false, title: '', data: null });

  // Confirm dialog
  const [confirm, setConfirm] = useState<{ open: boolean; title: string; message: string; onConfirm: () => void }>({
    open: false, title: '', message: '', onConfirm: () => {},
  });

  const load = useCallback(async () => {
    if (createMode) {
      setTemplate(null);
      setTemplateName('');
      setCategory('mission');
      setContent('');
      setDescription('');
      setDirty(false);
      setError('');
      setLoading(false);
      return;
    }

    if (!name) return;
    try {
      setLoading(true);
      const result = await getPromptTemplate(name);
      setTemplate(result);
      setTemplateName(result.name);
      setCategory(result.category);
      setContent(result.content);
      setDescription(result.description ?? '');
      setDirty(false);
      setError('');
    } catch (err) {
      setTemplate(null);
      setError(err instanceof Error ? err.message : t('Failed to load prompt template.'));
    } finally {
      setLoading(false);
    }
  }, [createMode, name, t]);

  useEffect(() => { void load(); }, [load]);

  function handleTemplateNameChange(value: string) {
    setTemplateName(value);
    setDirty(true);
  }

  function handleCategoryChange(value: string) {
    setCategory(value);
    setDirty(true);
  }

  function handleContentChange(value: string) {
    setContent(value);
    setDirty(true);
  }

  function handleDescriptionChange(value: string) {
    setDescription(value);
    setDirty(true);
  }

  async function handleSave() {
    const normalizedName = templateName.trim();
    const normalizedCategory = category.trim();
    const normalizedDescription = description.trim();

    if (createMode) {
      if (!normalizedName) {
        setError(t('Template name is required.'));
        return;
      }

      if (!normalizedCategory) {
        setError(t('Template category is required.'));
        return;
      }

      if (!content.trim()) {
        setError(t('Template content is required.'));
        return;
      }

      try {
        setSaving(true);
        const result = await createPromptTemplate({
          name: normalizedName,
          category: normalizedCategory,
          content,
          description: normalizedDescription || undefined,
          active: true,
        });
        setTemplate(result);
        setTemplateName(result.name);
        setCategory(result.category);
        setContent(result.content);
        setDescription(result.description ?? '');
        setDirty(false);
        setError('');
        pushToast('success', t('Template "{{name}}" created.', { name: result.name }));
        navigate(`/prompt-templates/${encodeURIComponent(result.name)}`, { replace: true });
      } catch (err) {
        setError(err instanceof Error ? err.message : t('Create failed.'));
      } finally {
        setSaving(false);
      }
      return;
    }

    if (!name || !template) return;

    try {
      setSaving(true);
      const result = await updatePromptTemplate(name, { content, description: normalizedDescription || undefined });
      setTemplate(result);
      setTemplateName(result.name);
      setCategory(result.category);
      setContent(result.content);
      setDescription(result.description ?? '');
      setDirty(false);
      setError('');
      pushToast('success', t('Template saved.'));
    } catch (err) {
      setError(err instanceof Error ? err.message : t('Save failed.'));
    } finally {
      setSaving(false);
    }
  }

  async function handleDuplicate() {
    if (!template) return;
    try {
      setSaving(true);
      const created = await createPromptTemplate(buildPromptTemplateDuplicatePayload(template));
      pushToast('success', t('Template "{{name}}" duplicated.', { name: created.name }));
      navigate(`/prompt-templates/${encodeURIComponent(created.name)}`);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : t('Duplicate failed.'));
    } finally {
      setSaving(false);
    }
  }

  function handleReset() {
    if (!template || !template.isBuiltIn) return;
    setConfirm({
      open: true,
      title: t('Reset to Default'),
      message: t('Reset "{{name}}" to its built-in default content? Your customizations will be lost.', { name: template.name }),
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        try {
          const result = await resetPromptTemplate(template.name);
          setTemplate(result);
          setContent(result.content);
          setDescription(result.description ?? '');
          setDirty(false);
          pushToast('success', t('Template reset to default.'));
        } catch {
          setError(t('Reset failed.'));
        }
      },
    });
  }

  function insertParameter(param: string) {
    const textarea = textareaRef.current;
    if (!textarea) return;

    const start = textarea.selectionStart;
    const end = textarea.selectionEnd;
    const newContent = content.substring(0, start) + param + content.substring(end);
    setContent(newContent);
    setDirty(true);

    // Restore cursor position after the inserted text
    requestAnimationFrame(() => {
      textarea.focus();
      textarea.selectionStart = start + param.length;
      textarea.selectionEnd = start + param.length;
    });
  }

  if (loading) return <p className="text-dim">{t('Loading...')}</p>;
  if (!createMode && error && !template) return <ErrorModal error={error} onClose={() => setError('')} />;
  if (!createMode && !template) return <p className="text-dim">{t('Template not found.')}</p>;

  return (
    <div>
      <PageHeader
        breadcrumb={[
          { label: t('Prompt Templates'), to: '/configuration?tab=prompts' },
          { label: createMode ? t('Create') : templateName },
        ]}
        title={createMode ? t('Create Prompt Template') : templateName}
        actions={
          <>
            {createMode ? (
              <span className={`tag ${(category || 'mission').toLowerCase()}`} title={t('Template category: the part of Armada that uses this template, such as employee, mission, commit or landing.')}>{t(category || 'mission')}</span>
            ) : (
              <>
                <span className={`tag ${template!.category.toLowerCase()}`} title={t('Template category: the part of Armada that uses this template, such as employee, mission, commit or landing.')}>{t(template!.category)}</span>
                {template!.isBuiltIn && <span className="tag built-in" title={t('Ships with Armada. It cannot be deleted, and Reset to Default restores its original text.')}>{t('Built-in')}</span>}
                <ActionMenu id={`template-${template!.name}`} items={[
                  { label: 'Duplicate|verb', title: 'Create a copy of this template under a new name, then open it. Armada only uses the copy where something refers to that new name.', onClick: () => void handleDuplicate() },
                  { label: 'View JSON', title: 'Show this template\'s full record as JSON, as the API returns it.', onClick: () => setJsonData({ open: true, title: t('Template: {{name}}', { name: template!.name }), data: template }) },
                  ...(template!.isBuiltIn && canEditThis ? [{ label: 'Reset to Default', danger: true as const, title: 'Replace this built-in template\'s text with the version that ships with Armada. Your edits are lost. You confirm first.', onClick: handleReset }] : []),
                ]} />
              </>
            )}
          </>
        }
      />

      <ErrorModal error={error} onClose={() => setError('')} />
      <JsonViewer open={jsonData.open} title={jsonData.title} data={jsonData.data} onClose={() => setJsonData({ open: false, title: '', data: null })} />
      <ConfirmDialog
        open={confirm.open}
        title={confirm.title}
        message={confirm.message}
        onConfirm={confirm.onConfirm}
        onCancel={() => setConfirm(c => ({ ...c, open: false }))}
      />

      <style>{`
        .template-editor-layout {
          display: grid;
          grid-template-columns: 1fr 340px;
          gap: 1.5rem;
          margin-top: 1rem;
        }
        @media (max-width: 900px) {
          .template-editor-layout {
            grid-template-columns: 1fr;
          }
        }
        .template-editor-panel {
          display: flex;
          flex-direction: column;
          gap: 0.75rem;
        }
        .template-editor-textarea {
          width: 100%;
          min-height: 500px;
          font-family: 'SF Mono', 'Fira Code', 'Cascadia Code', Consolas, monospace;
          font-size: 0.875em;
          line-height: 1.5;
          padding: 12px;
          border: 1px solid var(--border);
          border-radius: 6px;
          background: var(--input-bg);
          color: var(--text);
          resize: vertical;
          tab-size: 2;
        }
        .template-editor-textarea:focus {
          outline: none;
          border-color: var(--accent);
          box-shadow: 0 0 0 2px rgba(59, 130, 246, 0.15);
        }
        .template-description-input {
          width: 100%;
          padding: 8px 12px;
          border: 1px solid var(--border);
          border-radius: 6px;
          background: var(--input-bg);
          color: var(--text);
          font-size: 0.9em;
        }
        .template-description-input:focus {
          outline: none;
          border-color: var(--accent);
          box-shadow: 0 0 0 2px rgba(59, 130, 246, 0.15);
        }
        .template-meta-field {
          display: grid;
          gap: 0.35rem;
        }
        .template-meta-label {
          font-size: 0.85em;
          color: var(--text-dim);
        }
        .template-param-panel {
          border: 1px solid var(--border);
          border-radius: 6px;
          background: var(--bg-card);
          padding: 1rem;
          max-height: 700px;
          overflow-y: auto;
        }
        .template-param-panel h4 {
          margin: 0 0 0.75rem 0;
          font-size: 0.95em;
          color: var(--text-dim);
        }
        .template-param-group {
          margin-bottom: 1rem;
        }
        .template-param-group:last-child {
          margin-bottom: 0;
        }
        .template-param-group-label {
          font-size: 0.8em;
          font-weight: 600;
          text-transform: uppercase;
          letter-spacing: 0.05em;
          color: var(--text-dim);
          margin-bottom: 0.4rem;
          padding-bottom: 0.25rem;
          border-bottom: 1px solid var(--border);
        }
        .template-param-item {
          display: flex;
          align-items: baseline;
          gap: 0.5rem;
          padding: 4px 0;
          cursor: pointer;
          border-radius: 3px;
          transition: background 0.15s;
        }
        .template-param-item:hover {
          background: var(--bg-hover);
        }
        .template-param-name {
          font-family: 'SF Mono', 'Fira Code', 'Cascadia Code', Consolas, monospace;
          font-size: 0.8em;
          color: var(--accent);
          white-space: nowrap;
          flex-shrink: 0;
        }
        .template-param-desc {
          font-size: 0.78em;
          color: var(--text-dim);
          overflow: hidden;
          text-overflow: ellipsis;
          white-space: nowrap;
        }
        .template-editor-actions {
          display: flex;
          gap: 0.5rem;
          align-items: center;
        }
        .template-char-count {
          font-size: 0.8em;
          color: var(--text-dim);
          margin-left: auto;
        }
        .template-dirty-indicator {
          display: inline-block;
          width: 8px;
          height: 8px;
          border-radius: 50%;
          background: #f0a040;
          margin-left: 0.25rem;
        }
      `}</style>

      {/* Template Info */}
      <div className="detail-grid">
        {createMode ? (
          <>
            <label className="detail-field template-meta-field" title={t(TEMPLATE_NAME_TIP)}>
              <span className="detail-label">{t('Name')}</span>
              <input
                className="template-description-input"
                title={t(TEMPLATE_NAME_TIP)}
                value={templateName}
                onChange={e => handleTemplateNameChange(e.target.value)}
                placeholder={t('mission.rules.custom')}
              />
            </label>
            <label className="detail-field template-meta-field" title={t(TEMPLATE_CATEGORY_TIP)}>
              <span className="detail-label">{t('Category')}</span>
              <input
                className="template-description-input"
                title={t(TEMPLATE_CATEGORY_TIP)}
                list="prompt-template-category-options"
                value={category}
                onChange={e => handleCategoryChange(e.target.value)}
                placeholder={t('mission')}
              />
              <datalist id="prompt-template-category-options">
                {PROMPT_TEMPLATE_CATEGORY_OPTIONS.map(option => (
                  <option key={option} value={option} />
                ))}
              </datalist>
            </label>
            <div className="detail-field">
              <span className="detail-label" title={t('Templates you create are custom: they can be edited or deleted, and have no built-in default to reset to.')}>{t('Type')}</span>
              <span>{t('Custom template')}</span>
            </div>
          </>
        ) : (
          <>
            <div className="detail-field">
              <span className="detail-label" title={t('Unique template ID. Armada looks templates up by name, not ID.')}>{t('ID')}</span>
              <span className="id-display">
                <span className="mono">{template!.id}</span>
                <CopyButton text={template!.id} />
              </span>
            </div>
            <div className="detail-field"><span className="detail-label" title={t('Marks the template as in use or retired. It is a label only: Armada still uses inactive templates.')}>{t('Active')}</span><StatusBadge status={template!.active !== false ? 'Active' : 'Inactive'} /></div>
            <div className="detail-field"><span className="detail-label">{t('Created')}</span><span>{formatDateTime(template!.createdUtc)}</span></div>
            <div className="detail-field"><span className="detail-label">{t('Last Updated')}</span><span>{template!.lastUpdateUtc ? formatDateTime(template!.lastUpdateUtc) : '-'}</span></div>
          </>
        )}
      </div>

      <div className="template-editor-layout">
        {/* Left: Editor Panel */}
        <div className="template-editor-panel">
          <label style={{ fontSize: '0.85em', color: 'var(--text-dim)' }} title={t(TEMPLATE_DESCRIPTION_TIP)}>
            {t('Description')}
            <input
              type="text"
              className="template-description-input"
              title={t(TEMPLATE_DESCRIPTION_TIP)}
              value={description}
              onChange={e => handleDescriptionChange(e.target.value)}
              placeholder={t('Template description...')}
            />
          </label>

          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <label style={{ fontSize: '0.85em', color: 'var(--text-dim)', margin: 0 }} title={t(TEMPLATE_CONTENT_TIP)}>
              {t('Template Content')}
              {dirty && <span className="template-dirty-indicator" title={t('You have unsaved changes. Click Save to keep them.')} />}
            </label>
            <span className="template-char-count" title={t('Length of the template text before placeholders are filled in.')}>{content.length} {t('characters')}</span>
          </div>

          <textarea
            ref={textareaRef}
            className="template-editor-textarea"
            aria-label={t('Template Content')}
            title={t(TEMPLATE_CONTENT_TIP)}
            value={content}
            onChange={e => handleContentChange(e.target.value)}
            rows={30}
            spellCheck={false}
          />

          <div className="template-editor-actions">
            <button
              className="btn btn-primary"
              onClick={handleSave}
              disabled={saving || !dirty || !canEditThis || (createMode && (!templateName.trim() || !category.trim() || !content.trim()))}
              title={createMode ? t('Create this template. Name, category and content are required.') : t('Save the description and content. Prompts built after saving use the new text; running missions keep theirs.')}
            >
              {saving ? t('Saving...') : t('Save')}
            </button>
            {template?.isBuiltIn && (
              <button
                className="btn"
                onClick={handleReset}
                disabled={saving}
                title={t('Replace this built-in template\'s text with the version that ships with Armada. Your edits are lost. You confirm first.')}
              >
                {t('Reset to Default')}
              </button>
            )}
            <button
              className="btn"
              onClick={() => navigate('/configuration?tab=prompts')}
              title={t('Return to the template list. Unsaved changes are discarded.')}
            >
              {t('Back')}
            </button>
          </div>
        </div>

        {/* Right: Parameter Reference Panel */}
        <div className="template-param-panel" role="region" aria-label={t('Parameters')} tabIndex={0}>
          <h4 title={t('Placeholders Armada fills in when it builds a prompt from this template. Not every placeholder applies to every category.')}>{t('Parameters')}</h4>
          <p style={{ fontSize: '0.78em', color: 'var(--text-dim)', margin: '0 0 0.75rem 0' }}>
            {t('Click a parameter to insert it at the cursor position.')}
          </p>
          {PARAMETER_GROUPS.map(group => (
            <div key={group.label} className="template-param-group">
              <div className="template-param-group-label">{t(group.label)}</div>
              {group.params.map(param => (
                <div
                  key={param.name}
                  className="template-param-item"
                  onClick={() => insertParameter(param.name)}
                  title={t('Insert {{name}} -- {{description}}', { name: param.name, description: t(param.description) })}
                >
                  <span className="template-param-name">{param.name}</span>
                  <span className="template-param-desc">{t(param.description)}</span>
                </div>
              ))}
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
