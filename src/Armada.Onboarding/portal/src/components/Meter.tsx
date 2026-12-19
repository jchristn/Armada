import { formatBytes } from '../lib/format';

interface MeterProps {
  label: string;
  /** Null when the service could not say: that is shown, and not as zero. */
  used: number | null | undefined;
  limit: number | null | undefined;
  /** What the numbers count; bytes are shown as KB, MB or GB. */
  unit?: 'count' | 'bytes';
}

/** Usage against a limit; a null limit is unlimited. */
export function Meter({ label, used, limit, unit = 'count' }: MeterProps) {
  const known = used !== null && used !== undefined;
  const value = used ?? 0;
  const unlimited = limit === null || limit === undefined;
  const ratio = unlimited || limit === 0 ? 0 : Math.min(1, value / (limit as number));
  const level = unlimited ? 'ok' : ratio >= 1 ? 'full' : ratio >= 0.8 ? 'high' : 'ok';
  const show = (n: number) => (unit === 'bytes' ? formatBytes(n) : String(n));
  const text = known
    ? unlimited ? `${show(value)} used, no limit` : `${show(value)} of ${show(limit as number)}`
    : unlimited ? 'Not known, no limit' : `Not known, limit ${show(limit as number)}`;
  return (
    <div className="meter">
      <div className="meter-head">
        <span className="meter-label">{label}</span>
        <span className="meter-value">{text}</span>
      </div>
      {known && !unlimited && (
        <meter
          className={`meter-bar meter-${level}`}
          min={0}
          max={limit as number}
          value={Math.min(value, limit as number)}
          aria-label={`${label}: ${text}`}
        />
      )}
    </div>
  );
}
