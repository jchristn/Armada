import { useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, testTrigger } from 'armada-ai-client';
import type { Trigger, TriggerTestResult } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { permissionName } from '../../lib/approvals';
import { FIRE_RESULT_TEXT, hasEvents, samplePayload, startedHref, testResultText } from '../../lib/triggers';
import DialogShell from '../shared/DialogShell';

interface TestFireDialogProps {
  trigger: Trigger;
  onClose: () => void;
  /** A test was fired for real and is in the log. */
  onFired: () => void;
}

/** Try a trigger with a sample: first only look at what it would start and what the employee would read, then fire it. */
export default function TestFireDialog({ trigger, onClose, onFired }: TestFireDialogProps) {
  const { t } = useLocale();
  const [sample] = useState(() => samplePayload(trigger));
  const [eventName, setEventName] = useState(sample.eventName);
  const [payload, setPayload] = useState(sample.payload);
  const [result, setResult] = useState<TriggerTestResult | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function run(fire: boolean) {
    try {
      setBusy(true);
      setError('');
      setResult(await testTrigger(trigger.id, payload, eventName.trim() || undefined, fire));
      if (fire) onFired();
    } catch (err: unknown) {
      setResult(null);
      setError(apiErrorMessage(err, t('The test could not run.')));
    } finally {
      setBusy(false);
    }
  }

  const started = result?.fire ? startedHref(result.fire) : null;
  return (
    <DialogShell open size="lg" title={t('Test {{name}}', { name: trigger.name })} subtitle={t('Change the sample if you like. A preview starts nothing.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Close')}</button>
          <button type="button" className="btn" onClick={() => void run(true)} disabled={busy || !payload.trim()} title={t('Starts the work for real. The log marks it as a test.')}>{t('Fire it for real')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void run(false)} disabled={busy || !payload.trim()}>{busy ? t('Working...') : t('Preview')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div aria-live="polite">
        {result && (
          <section className="revision-section">
            <p><strong>{result.fire ? t(FIRE_RESULT_TEXT[result.fire.result ?? 'Waiting']) : t('Preview')}:</strong> {testResultText(t, result)} {started && <Link to={started}>{t('Open what it started')}</Link>}</p>
            {result.fire?.resultMessage && <p className="text-dim">{result.fire.resultMessage}</p>}
            {result.outcome === 'Accepted' && <p className="text-dim">{result.authorityKinds.length === 0 ? t('It asks you before it does anything other than read and answer.') : t('Without asking it may: {{permissions}}.', { permissions: result.authorityKinds.map((kind) => permissionName(t, kind)).join(', ') })}</p>}
            {result.delivered && (
              <>
                <h4 id="test-delivered">{t('What the employee reads')}</h4>
                <pre className="text-diff" tabIndex={0} aria-labelledby="test-delivered">{result.delivered}</pre>
              </>
            )}
          </section>
        )}
      </div>
      <div className="form-stack">
        {hasEvents(trigger.kind) && <label className="form-field"><span>{t('Event')}</span><input type="text" className="mono" value={eventName} onChange={(event) => setEventName(event.target.value)} disabled={busy} spellCheck={false} /></label>}
        <label className="form-field"><span>{trigger.kind === 'Chat' ? t('Message') : t('What arrives (JSON)')}</span><textarea className={trigger.kind === 'Chat' ? undefined : 'mono'} rows={trigger.kind === 'Chat' ? 4 : 12} value={payload} onChange={(event) => setPayload(event.target.value)} disabled={busy} spellCheck={false} /></label>
      </div>
    </DialogShell>
  );
}
