import { useState, type FormEvent } from 'react';
import { apiErrorMessage, probeRegistry } from 'armada-ai-client';
import type { PackageRegistry, RegistryProbeResult } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { PROBE_BADGE, probeText } from '../../lib/registries';
import WordBadge from '../shared/WordBadge';

/** Ask the registry whether a version is free. It reads and never publishes. */
export default function RegistryProbeCard({ registry, onAsked }: { registry: PackageRegistry; onAsked?: () => void }) {
  const { t, formatDateTime } = useLocale();
  const [name, setName] = useState(registry.packages[0]?.package ?? '');
  const [version, setVersion] = useState('');
  const [result, setResult] = useState<RegistryProbeResult | null>(null);
  const [asking, setAsking] = useState(false);
  const [error, setError] = useState('');

  async function ask(event: FormEvent) {
    event.preventDefault();
    if (!name.trim() || !version.trim()) return;
    try {
      setAsking(true);
      setError('');
      setResult(await probeRegistry(registry.id, { package: name.trim(), version: version.trim() }));
      onAsked?.();
    } catch (err: unknown) {
      setResult(null);
      setError(apiErrorMessage(err, t('The registry could not be asked.')));
    } finally {
      setAsking(false);
    }
  }

  return (
    <section className="card artifact-card" aria-labelledby="registry-probe">
      <h3 id="registry-probe">{t('Is a version free?')}</h3>
      <p className="text-dim">{t('Armada asks the registry. Nothing is published.')}</p>
      <form className="registry-probe" onSubmit={(event) => void ask(event)}>
        <label className="form-field"><span>{t('Package')}</span><input type="text" className="mono" list="registry-probe-packages" value={name} onChange={(event) => setName(event.target.value)} spellCheck={false} /></label>
        <datalist id="registry-probe-packages">{registry.packages.map((entry) => <option key={entry.package} value={entry.package} />)}</datalist>
        <label className="form-field"><span>{t('Version')}</span><input type="text" className="mono" value={version} placeholder="1.4.0" onChange={(event) => setVersion(event.target.value)} spellCheck={false} /></label>
        <button type="submit" className="btn btn-primary" disabled={asking || !name.trim() || !version.trim()}>{asking ? t('Asking...') : t('Ask')}</button>
      </form>
      <div role="status">
        {error && <p className="alert alert-error">{error}</p>}
        {result && (
          <>
            <p><WordBadge badge={PROBE_BADGE[result.state]} /> {probeText(t, result)}</p>
            {(result.digest || result.files.length > 0) && <dl className="approval-facts">
              {result.digest && <div><dt>{t('Hash')}</dt><dd><code>{result.digest}</code></dd></div>}
              {result.files.map((file) => <div key={file.name}><dt>{file.name}</dt><dd><code>{file.digest ?? '-'}</code></dd></div>)}
            </dl>}
            <p className="text-dim">{result.usedCredential ? t('Asked with the key at {{time}}.', { time: formatDateTime(result.checkedUtc) }) : t('Asked without a key at {{time}}.', { time: formatDateTime(result.checkedUtc) })}</p>
          </>
        )}
      </div>
    </section>
  );
}
