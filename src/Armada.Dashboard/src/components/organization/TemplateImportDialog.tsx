import { useId, useState, type ChangeEvent } from 'react';
import { apiErrorMessage, importEmployeeTemplate } from 'armada-ai-client';
import type { EmployeeTemplate } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import DialogShell from '../shared/DialogShell';

/** Add a template from a role file: markdown with front matter (title, duties, reports to). */
export default function TemplateImportDialog({ onClose, onImported }: { onClose: () => void; onImported: (template: EmployeeTemplate) => void }) {
  const { t } = useLocale();
  const textId = useId();
  const [markdown, setMarkdown] = useState('');
  const [name, setName] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  async function readFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    if (file) setMarkdown(await file.text());
  }

  async function save() {
    try {
      setSaving(true);
      setError('');
      onImported(await importEmployeeTemplate({ markdown, name: name.trim() || null }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The role file could not be imported.')));
    } finally {
      setSaving(false);
    }
  }

  return (
    <DialogShell open size="lg" title={t('Import a role file')} onClose={onClose} dismissible={!saving}
      subtitle={t('A markdown file whose front matter names the title, the duties and the role it reports to. The rest is its instructions.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={saving}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void save()} disabled={!markdown.trim() || saving}>{saving ? t('Importing...') : t('Import')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-stack">
        <label className="form-field">
          <span>{t('Role file')}</span>
          <input type="file" accept=".md,text/markdown" onChange={(event) => void readFile(event)} disabled={saving} />
        </label>
        <label className="form-field" htmlFor={textId}>
          <span>{t('Or paste it')}</span>
          <textarea id={textId} rows={12} className="mono" value={markdown} onChange={(event) => setMarkdown(event.target.value)} disabled={saving} />
        </label>
        <label className="form-field">
          <span>{t('Template name (optional)')}</span>
          <input type="text" value={name} onChange={(event) => setName(event.target.value)} disabled={saving} />
        </label>
      </div>
    </DialogShell>
  );
}
