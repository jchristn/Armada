import { useState, type ReactNode } from 'react';
import { apiErrorMessage, pauseStandingOrder, resumeStandingOrder, wakeStandingOrder } from 'armada-ai-client';
import type { StandingOrder } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import DialogShell from '../shared/DialogShell';
import ErrorModal from '../shared/ErrorModal';

/** Pause, resume and wake a standing order, with the dialogs they need. `onChanged` runs after each. */
export function useOrderActions(onChanged: () => void): {
  pause: (order: StandingOrder) => void;
  resume: (order: StandingOrder) => Promise<void>;
  wake: (order: StandingOrder) => void;
  dialogs: ReactNode;
} {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [asking, setAsking] = useState<{ act: 'pause' | 'wake'; order: StandingOrder } | null>(null);
  const [text, setText] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function run(act: () => Promise<unknown>, done: string) {
    try {
      setBusy(true);
      await act();
      pushToast('success', done);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The standing order could not be changed.')));
    } finally {
      setBusy(false);
      setAsking(null);
    }
    onChanged();
  }

  const open = (act: 'pause' | 'wake') => (order: StandingOrder) => { setText(''); setAsking({ act, order }); };
  const name = asking?.order.definition.title ?? '';
  const pausing = asking?.act === 'pause';
  return {
    pause: open('pause'),
    wake: open('wake'),
    resume: (order) => run(() => resumeStandingOrder(order.id), order.state === 'Draft' ? t('{{name}} has started.', { name: order.definition.title }) : t('{{name}} wakes on its schedule again.', { name: order.definition.title })),
    dialogs: (
      <>
        {asking && (
          <DialogShell open title={pausing ? t('Pause {{name}}?', { name }) : t('Wake {{name}} now?', { name })} onClose={() => setAsking(null)} dismissible={!busy}
            footer={(
              <>
                <button type="button" className="btn" onClick={() => setAsking(null)} disabled={busy}>{t('Cancel')}</button>
                <button type="button" className="btn btn-primary" disabled={busy} onClick={() => void run(
                  () => (pausing ? pauseStandingOrder(asking.order.id, text.trim() || null) : wakeStandingOrder(asking.order.id, text.trim() || null)),
                  pausing ? t('{{name}} is paused.', { name }) : t('{{name}} is waking up.', { name }),
                )}>{pausing ? t('Pause') : t('Wake now')}</button>
              </>
            )}>
            <p>{pausing ? t('It wakes nobody until you resume it. A wake that runs now goes on.') : t('This does not change its schedule.')}</p>
            <label className="form-field"><span>{pausing ? t('Reason (optional)') : t('What it should know (optional)')}</span><textarea rows={3} value={text} onChange={(event) => setText(event.target.value)} disabled={busy} /></label>
          </DialogShell>
        )}
        <ErrorModal error={error} onClose={() => setError('')} />
      </>
    ),
  };
}
