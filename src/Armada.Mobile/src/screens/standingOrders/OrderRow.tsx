import type { StandingOrder } from 'armada-ai-client/types/models';
import { orderWord } from '@dashboard/lib/executiveRecords';
import { scheduleText, WAKE_OUTCOME_NAME } from '@dashboard/lib/standingOrders';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { useLocale } from '../../i18n/LocaleContext';
import { canPause, canResume, resumeLabel, type OrderActions } from './useOrderActions';

/** One standing order in a list: who holds it, when it wakes next, and how its last wake ended. Swipe to pause or resume it. */
export function OrderRow({ order, actions, showEmployee = true, selected, onPress }: {
  order: StandingOrder;
  actions: OrderActions;
  showEmployee?: boolean;
  selected?: boolean;
  onPress: () => void;
}) {
  const { t, formatRelativeTime } = useLocale();
  const word = orderWord(order);
  const last = order.lastOutcome ? t('Last wake: {{outcome}}', { outcome: t(WAKE_OUTCOME_NAME[order.lastOutcome]) }) : t('No wake yet');
  const next = order.state === 'Active' && !order.isHeld && order.nextDueUtc ? t('Next wake {{when}}', { when: formatRelativeTime(order.nextDueUtc) }) : scheduleText(t, order.definition);
  return (
    <ResourceRow
      title={order.definition.title}
      subtitle={[showEmployee ? order.employeeName ?? order.employeeId : '', next, last].filter(Boolean).join('. ')}
      badge={{ label: t(word.text), tone: word.tone }}
      selected={selected}
      onPress={onPress}
      actions={[
        ...(canPause(order) ? [{ key: 'pause', label: t('Pause'), icon: 'pause-outline' as const, onPress: () => actions.pause(order) }] : []),
        ...(canResume(order) ? [{ key: 'resume', label: t(resumeLabel(order)), icon: 'play-outline' as const, onPress: () => actions.resume(order) }] : []),
      ]}
      testID={`order-${order.id}`}
    />
  );
}
