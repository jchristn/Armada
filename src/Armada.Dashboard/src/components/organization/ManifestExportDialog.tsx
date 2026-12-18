import { useEffect, useState } from 'react';
import { apiErrorMessage, exportManifest } from 'armada-ai-client';
import type { ManifestExport } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import CopyButton from '../shared/CopyButton';
import DialogShell from '../shared/DialogShell';
import { LoadingState } from '../shared/StateBlocks';

/** The organization as a manifest file: the employees, the tree and the authority as requests. Secrets never go in it. */
export default function ManifestExportDialog({ onClose }: { onClose: () => void }) {
  const { t } = useLocale();
  const [manifest, setManifest] = useState<ManifestExport | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    exportManifest()
      .then((result) => { if (active) setManifest(result); })
      .catch((err: unknown) => { if (active) setError(apiErrorMessage(err, t('The organization could not be exported.'))); });
    return () => { active = false; };
  }, [t]);

  function download() {
    if (!manifest) return;
    const url = URL.createObjectURL(new Blob([manifest.text], { type: 'application/yaml' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'organization.yaml';
    link.click();
    URL.revokeObjectURL(url);
  }

  return (
    <DialogShell open size="lg" title={t('Export the organization')} onClose={onClose}
      subtitle={t('A manifest holds the employees, the tree, duties, instructions, routing and the authority as requests. Secrets and secret grants are never written.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose}>{t('Close')}</button>
          <button type="button" className="btn btn-primary" onClick={download} disabled={!manifest} title={t('Save the manifest as organization.yaml.')}>{t('Download')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {!manifest && !error && <LoadingState />}
      {manifest && (
        <>
          <p className="text-dim">{t('{count, plural, one {# employee} other {# employees}}', { count: manifest.employeeCount })}. {t('Format {{version}}.', { version: manifest.apiVersion })}</p>
          {manifest.notes.length > 0 && <ul className="manifest-notes">{manifest.notes.map((note) => <li key={note}>{note}</li>)}</ul>}
          <div className="ask-confirm-pre-wrap">
            <pre className="manifest-text" aria-label={t('Manifest')} tabIndex={0}>{manifest.text}</pre>
            <CopyButton text={manifest.text} title={t('Copy the manifest to the clipboard.')} />
          </div>
        </>
      )}
    </DialogShell>
  );
}
