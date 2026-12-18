import { useId, useState, type ReactNode } from 'react';
import { apiErrorMessage, snoozeInboxItem } from 'armada-ai-client';
import { useLocale } from '../../context/LocaleContext';
import { SNOOZE_CHOICES } from '../../lib/approvals';
import DialogShell from '../shared/DialogShell';

interface ApprovalChoicesProps {
  /** Id of the request, to put it aside by. */
  itemId: string;
  /** Id of the text that says what the choices act on, for screen readers. */
  describedBy?: string;
  onApprove: () => Promise<void>;
  onDeny: (reason: string) => Promise<void>;
  /** "Approve and allow from now on": left out where nothing lasting can be allowed. */
  always?: {
    /** What the person is about to allow, or the fields to choose it. */
    body: ReactNode;
    ready: boolean;
    danger?: boolean;
    onConfirm: () => Promise<void>;
  } | null;
  /** The request left the list until `untilUtc`. */
  onSnoozed?: (untilUtc: string) => void;
}

type OpenDialog = 'deny' | 'always' | 'snooze' | null;

/** The four answers to every request: approve, deny with a reason, approve and allow from now on, or later. */
export default function ApprovalChoices({ itemId, describedBy, onApprove, onDeny, always, onSnoozed }: ApprovalChoicesProps) {
  const { t, formatDateTime } = useLocale();
  const reasonId = useId();
  const [open, setOpen] = useState<OpenDialog>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [reason, setReason] = useState('');
  const [snoozedUntil, setSnoozedUntil] = useState('');

  async function run(act: () => Promise<void>) {
    setBusy(true);
    setError('');
    try {
      await act();
      setOpen(null);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The answer was not saved. Try again.')));
    } finally {
      setBusy(false);
    }
  }

  const show = (dialog: OpenDialog) => { setError(''); setReason(''); setOpen(dialog); };
  const close = () => { if (!busy) setOpen(null); };
  const snooze = (minutes: number) => run(async () => {
    const snoozed = await snoozeInboxItem(itemId, minutes);
    setSnoozedUntil(snoozed.untilUtc);
    onSnoozed?.(snoozed.untilUtc);
  });
  const problem = error && <div className="alert alert-error" role="alert">{error}</div>;
  const cancel = <button type="button" className="btn" onClick={close} disabled={busy}>{t('Cancel')}</button>;

  return (
    <div className="cli-perm-actions" onClick={(e) => e.stopPropagation()}>
      <button type="button" className="btn btn-sm btn-primary" aria-describedby={describedBy} onClick={() => void run(onApprove)} disabled={busy} title={t('Let it do this once, exactly as shown.')}>
        {busy && !open ? t('Working...') : t('Approve')}
      </button>
      <button type="button" className="btn btn-sm" aria-describedby={describedBy} onClick={() => show('deny')} disabled={busy} title={t('Refuse. Nothing runs. You can say why, so that it can try another way.')}>{t('Deny')}</button>
      {always && (
        <button type="button" className="btn btn-sm" aria-describedby={describedBy} onClick={() => show('always')} disabled={busy} title={t('Approve, and do not ask again for the same thing. You see what that covers first.')}>{t('Approve and allow from now on')}</button>
      )}
      <button type="button" className="btn btn-sm" aria-describedby={describedBy} onClick={() => show('snooze')} disabled={busy} title={t('Put this aside for a while. It stays open and other people still see it.')}>{t('Snooze')}</button>
      {!open && error && <span className="cli-perm-error" role="alert">{error}</span>}
      {snoozedUntil && <span className="text-dim" role="status">{t('Put aside until {{time}}.', { time: formatDateTime(snoozedUntil) })}</span>}

      <DialogShell open={open === 'deny'} title={t('Deny this request?')} subtitle={t('Nothing runs.')} onClose={close} dismissible={!busy}
        footer={<>{cancel}<button type="button" className="btn btn-danger" onClick={() => void run(() => onDeny(reason.trim()))} disabled={busy}>{busy ? t('Working...') : t('Deny')}</button></>}>
        {problem}
        <div className="form-group">
          <label htmlFor={reasonId}>{t('Reason (optional)')}</label>
          <textarea id={reasonId} rows={3} value={reason} onChange={(e) => setReason(e.target.value)} placeholder={t('For example: use the test script instead.')} title={t('The employee reads this and can try another way.')} />
        </div>
      </DialogShell>

      {always && (
        <DialogShell open={open === 'always'} title={t('Approve and allow from now on')} subtitle={t('It does this now, and does not ask you again for what is listed here.')} onClose={close} dismissible={!busy}
          footer={<>{cancel}<button type="button" className={`btn ${always.danger ? 'btn-danger' : 'btn-primary'}`} onClick={() => void run(always.onConfirm)} disabled={busy || !always.ready}>{busy ? t('Working...') : t('Approve and allow')}</button></>}>
          {problem}
          {always.body}
        </DialogShell>
      )}

      <DialogShell open={open === 'snooze'} title={t('Put this aside')} subtitle={t('It comes back by itself. Nothing runs before somebody answers.')} onClose={close} dismissible={!busy} footer={cancel}>
        {problem}
        <div className="approval-snooze">
          {SNOOZE_CHOICES.map((choice) => <button key={choice.minutes} type="button" className="btn" disabled={busy} onClick={() => void snooze(choice.minutes)}>{t(choice.label)}</button>)}
        </div>
      </DialogShell>
    </div>
  );
}
