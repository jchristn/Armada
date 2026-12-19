import { useEffect, useRef, useState } from 'react';
import { apiErrorMessage, enumerateArtifacts, uploadArtifact } from 'armada-ai-client';
import type { Artifact } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { formatBytes } from '../../lib/format';
import '../artifacts/Artifacts.css';

const RECENT = 100;

interface SeedArtifactsProps {
  value: readonly Artifact[];
  onChange: (artifacts: Artifact[]) => void;
  disabled?: boolean;
}

/** The files that work in a scratch directory starts with: artifacts Armada has, or files put in now. */
export default function SeedArtifacts({ value, onChange, disabled }: SeedArtifactsProps) {
  const { t, formatDateTime } = useLocale();
  const [stored, setStored] = useState<Artifact[]>([]);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState('');
  const input = useRef<HTMLInputElement>(null);
  useEffect(() => { enumerateArtifacts({ maxResults: RECENT }).then((page) => setStored(page.objects)).catch(() => undefined); }, []);
  const offered = stored.filter((artifact) => !value.some((chosen) => chosen.id === artifact.id));

  async function upload(files: FileList | null) {
    if (!files || files.length === 0) return;
    const added: Artifact[] = [];
    try {
      setUploading(true);
      setError('');
      for (const file of Array.from(files)) added.push(await uploadArtifact(file));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The file could not be stored.')));
    } finally {
      // A file that was stored before another failed is kept: it is in Armada now.
      if (added.length > 0) onChange([...value, ...added]);
      setUploading(false);
      if (input.current) input.current.value = '';
    }
  }

  return (
    <div className="form-group" role="group" aria-label={t('Files it starts with')}>
      <div className="form-label-row"><span>{t('Files it starts with')}</span></div>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {value.length > 0 && (
        <ul className="artifact-list">
          {value.map((artifact) => (
            <li key={artifact.id}><span data-i18n-skip="true">{artifact.name}</span> <span className="text-dim">{formatBytes(artifact.sizeBytes)}</span> <button type="button" className="btn btn-sm" disabled={disabled} onClick={() => onChange(value.filter((chosen) => chosen.id !== artifact.id))} aria-label={t('Remove {{name}}', { name: artifact.name })}>{t('Remove')}</button></li>
          ))}
        </ul>
      )}
      <div className="artifact-add">
        {offered.length > 0 && (
          <select value="" disabled={disabled || uploading} aria-label={t('Add a stored artifact')} onChange={(event) => { const chosen = offered.find((artifact) => artifact.id === event.target.value); if (chosen) onChange([...value, chosen]); }}>
            <option value="">{t('Add a stored artifact')}</option>
            {offered.map((artifact) => <option key={artifact.id} value={artifact.id}>{artifact.name} ({formatDateTime(artifact.createdUtc)})</option>)}
          </select>
        )}
        <input ref={input} type="file" multiple hidden onChange={(event) => void upload(event.target.files)} aria-label={t('Add a file from this computer')} />
        <button type="button" className="btn btn-sm" disabled={disabled || uploading} onClick={() => input.current?.click()}>{uploading ? t('Uploading...') : t('Add a file from this computer')}</button>
      </div>
    </div>
  );
}
