import type { GuardLimitInForce } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { guardShare } from '../../lib/guards';
import '../feedback/Feedback.css';

const LEVEL_CLASS = { ok: '', near: ' usage-bar-warning', reached: ' usage-bar-danger' } as const;

/** How much of a limit is used, as a bar with its numbers for screen readers. Nothing where no use is known. */
export default function GuardMeter({ limit, label }: { limit: Pick<GuardLimitInForce, 'used' | 'limit' | 'enabled'>; label: string }) {
  const { locale } = useLocale();
  const share = guardShare(limit);
  if (!share) return null;
  return (
    <div className={`usage-bar${LEVEL_CLASS[share.level]}`} role="meter" aria-label={label} aria-valuemin={0} aria-valuemax={limit.limit} aria-valuenow={Math.min(limit.used ?? 0, limit.limit)} aria-valuetext={`${(limit.used ?? 0).toLocaleString(locale)} / ${limit.limit.toLocaleString(locale)}`}>
      <span className="usage-bar-fill" style={{ width: `${share.share * 100}%` }} />
    </div>
  );
}
