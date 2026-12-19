import type { ReactElement } from 'react';
import { pauseStandingOrder, resumeStandingOrder, wakeStandingOrder } from 'armada-ai-client';
import type { StandingOrder } from 'armada-ai-client/types/models';
import { useConfirm } from '../../components/resource/ResourceRow';
import { useLocale } from '../../i18n/LocaleContext';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { errorText } from '../../resource/useLoad';

export interface OrderActions {
  pause: (order: StandingOrder) => void;
  resume: (order: StandingOrder) => void;
  wake: (order: StandingOrder) => void;
  dialog: ReactElement;
}

/** Whether an order can be paused now: it wakes, or waits for a freeze to end. */
export const canPause = (order: StandingOrder) => order.state === 'Active' || order.state === 'Frozen';

/** Whether an order can be resumed now: it is paused or a draft, or a wake holds it until a person answers. */
export const canResume = (order: StandingOrder) => order.state === 'Paused' || order.state === 'Draft' || (order.state === 'Active' && order.isHeld);

/** What resuming is called: a draft never ran, so it starts. */
export const resumeLabel = (order: StandingOrder) => (order.state === 'Draft' ? 'Start the order' : 'Resume the order');

/** Pause, resume and wake a standing order, each after a confirmation that says what follows. The server decides who may. */
export function useOrderActions(onChanged: () => void): OrderActions {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const { refresh } = useApprovals();
  const { confirm, dialog } = useConfirm('order-confirm');

  async function run(act: () => Promise<unknown>, done: string) {
    try {
      await act();
      pushToast('success', done);
      // A held order is an item of Needs You, so answering it here takes it off that list too.
      void refresh();
    } catch (err: unknown) {
      pushToast('error', errorText(err, t('The change could not be saved.')));
    }
    onChanged();
  }

  return {
    dialog,
    pause: (order) => confirm({
      title: t('Pause the order'),
      message: `${order.definition.title}\n\n${t('The order stops waking until someone resumes it.')}`,
      confirmLabel: t('Pause'),
      onConfirm: () => run(() => pauseStandingOrder(order.id), t('The standing order is paused.')),
    }),
    resume: (order) => confirm({
      title: t(resumeLabel(order)),
      message: `${order.definition.title}\n\n${t(order.state === 'Draft' ? 'It starts to wake by itself.' : 'The order goes back to its schedule.')}`,
      confirmLabel: t(resumeLabel(order)),
      onConfirm: () => run(() => resumeStandingOrder(order.id), t(order.state === 'Draft' ? 'The standing order is on.' : 'The standing order is back on its schedule.')),
    }),
    wake: (order) => confirm({
      title: t('Wake it now?'),
      message: `${order.definition.title}\n\n${t('It looks once, now. The schedule stays as it is.')}`,
      confirmLabel: t('Wake now'),
      onConfirm: () => run(() => wakeStandingOrder(order.id), t('It was woken.')),
    }),
  };
}
