interface MeterProps {
  label: string;
  used: number | null | undefined;
  limit: number | null | undefined;
}

/** Usage against a limit; a null limit is unlimited. */
export function Meter({ label, used, limit }: MeterProps) {
  const value = used ?? 0;
  const unlimited = limit === null || limit === undefined;
  const ratio = unlimited || limit === 0 ? 0 : Math.min(1, value / (limit as number));
  const level = unlimited ? 'ok' : ratio >= 1 ? 'full' : ratio >= 0.8 ? 'high' : 'ok';
  const text = unlimited ? `${value} used, no limit` : `${value} of ${limit}`;
  return (
    <div className="meter">
      <div className="meter-head">
        <span className="meter-label">{label}</span>
        <span className="meter-value">{text}</span>
      </div>
      {!unlimited && (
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
