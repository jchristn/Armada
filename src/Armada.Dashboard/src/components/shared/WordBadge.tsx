import { useLocale } from '../../context/LocaleContext';
import type { BadgeIcon, BadgeTone } from '../../lib/badgeTypes';
import CodeStatusBadge from './CodeStatusBadge';

/** A status badge from shared words: the text and the explanation are English catalog keys. */
export default function WordBadge({ badge }: { badge: { text: string; tone: BadgeTone; icon: BadgeIcon; detail?: string } }) {
  const { t } = useLocale();
  return <CodeStatusBadge label={t(badge.text)} tone={badge.tone} icon={badge.icon} title={badge.detail ? t(badge.detail) : undefined} />;
}
