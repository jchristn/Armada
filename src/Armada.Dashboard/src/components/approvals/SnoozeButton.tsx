import { useState } from 'react';
import { apiErrorMessage, snoozeInboxItem } from 'armada-ai-client';
import { useLocale } from '../../context/LocaleContext';
import { SNOOZE_CHOICES } from '../../lib/approvals';
import DialogShell from '../shared/DialogShell';

interface SnoozeButtonProps {
  /** One item, or several that are put aside together. */
  itemId: string | string[];
  describedBy?: string;
  disabled?: boolean;
  /** The request left the list until `untilUtc`. */
  onSnoozed?: (untilUtc: string) => void;
}

/** Put a request aside for a while: it stays open, and other people still see it. */
export default function SnoozeButton({ itemId, describedBy, disabled, onSnoozed }: SnoozeButtonProps) {
  const { t, formatDateTime } = useLocale();
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [until, setUntil] = useState('');

  async function snooze(minutes: number) {
    setBusy(true);
    setError('');
    try {
      let last = '';
      for (const id of Array.isArray(itemId) ? itemId : [itemId]) last = (await snoozeInboxItem(id, minutes)).untilUtc;
      setUntil(last);
      setOpen(false);
      onSnoozed?.(last);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The answer was not saved. Try again.')));
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      <button type="button" className="btn btn-sm" aria-describedby={describedBy} onClick={() => { setError(''); setOpen(true); }} disabled={disabled || busy} title={t('Put this aside for a while. It stays open and other people still see it.')}>{t('Snooze')}</button>
      {until && <span className="text-dim" role="status">{t('Put aside until {{time}}.', { time: formatDateTime(until) })}</span>}
      <DialogShell open={open} title={t('Put this aside')} subtitle={t('It comes back by itself. Nothing runs before somebody answers.')} onClose={() => { if (!busy) setOpen(false); }} dismissible={!busy}
        footer={<button type="button" className="btn" onClick={() => setOpen(false)} disabled={busy}>{t('Cancel')}</button>}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <div className="approval-snooze">
          {SNOOZE_CHOICES.map((choice) => <button key={choice.minutes} type="button" className="btn" disabled={busy} onClick={() => void snooze(choice.minutes)}>{t(choice.label)}</button>)}
        </div>
      </DialogShell>
    </>
  );
}
