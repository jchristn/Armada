import { useLocale } from '../../context/LocaleContext';
import { statusDescription, statusName } from '../../lib/statusDescriptions';

interface StatusBadgeProps {
  status: string;
  className?: string;
  /** Tooltip that replaces the status description, for example the reasons behind an Invalid status. */
  title?: string;
  /** Words (an English catalog key) shown in place of the status name. The status still decides the color. */
  text?: string;
}

export default function StatusBadge({ status, className = '', title, text }: StatusBadgeProps) {
  const { t } = useLocale();
  const normalized = (status || '').toLowerCase();
  const description = statusDescription(normalized);
  const tooltip = description ? t(description) : '';
  // A state that the catalog leaves as it is ("InProgress" in English) is written in words, as on the phone and in the terminal.
  const translated = text || status ? t(text || statusName(status)) : null;
  const words = translated !== null && translated === status && !text ? status.replace(/([a-z])([A-Z])/g, '$1 $2') : translated;

  return (
    <span
      className={`tag ${normalized} ${className}`.trim()}
      title={title || tooltip}
    >
      {words}
    </span>
  );
}
