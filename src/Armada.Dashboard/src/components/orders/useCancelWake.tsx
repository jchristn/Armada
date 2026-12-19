import { useState, type ReactNode } from 'react';
import { apiErrorMessage, cancelWake } from 'armada-ai-client';
import type { Wake } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import ConfirmDialog from '../shared/ConfirmDialog';
import ErrorModal from '../shared/ErrorModal';

/** Cancel a one-time wake that still waits, after a confirmation. `onChanged` runs afterwards, whatever came of it. */
export function useCancelWake(onChanged: () => void): { cancel: (wake: Wake) => void; dialogs: ReactNode } {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [asking, setAsking] = useState<Wake | null>(null);
  const [error, setError] = useState('');

  async function run(wake: Wake) {
    setAsking(null);
    try {
      await cancelWake(wake.id);
      pushToast('success', t('The wake is cancelled.'));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The wake could not be cancelled.')));
    }
    onChanged();
  }

  return {
    cancel: setAsking,
    dialogs: (
      <>
        <ConfirmDialog open={!!asking} title={t('Cancel this wake?')} message={t('The employee does not wake for it. You can set a new one at any time.')} confirmLabel={t('Cancel the wake')} cancelLabel={t('Keep it')}
          onConfirm={() => { if (asking) void run(asking); }} onCancel={() => setAsking(null)} />
        <ErrorModal error={error} onClose={() => setError('')} />
      </>
    ),
  };
}
