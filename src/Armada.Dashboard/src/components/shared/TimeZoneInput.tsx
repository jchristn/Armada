import { useId, useMemo } from 'react';

interface TimeZoneInputProps {
  /** Already-localized label. */
  label: string;
  value: string;
  onChange: (zone: string) => void;
  disabled?: boolean;
}

/** A time zone by its IANA name, with the names this browser knows as suggestions. */
export default function TimeZoneInput({ label, value, onChange, disabled }: TimeZoneInputProps) {
  const id = useId();
  const zones = useMemo(() => {
    try {
      const known = (Intl as unknown as { supportedValuesOf?: (key: 'timeZone') => string[] }).supportedValuesOf?.('timeZone') ?? [];
      return known.includes('UTC') ? known : ['UTC', ...known];
    } catch {
      return ['UTC'];
    }
  }, []);
  return (
    <label className="form-field"><span>{label}</span>
      <input type="text" list={id} value={value} onChange={(event) => onChange(event.target.value)} disabled={disabled} spellCheck={false} autoComplete="off" />
      <datalist id={id}>{zones.map((zone) => <option key={zone} value={zone} />)}</datalist>
    </label>
  );
}
