import { CopyField } from './CopyButton';

interface OneTimeSecretProps {
  /** What the secret is, for example "Bearer token". */
  label: string;
  value: string;
  id: string;
  onDone?: () => void;
}

/** A secret the service returns once: shown with a copy button and a clear warning. */
export function OneTimeSecret({ label, value, id, onDone }: OneTimeSecretProps) {
  return (
    <div className="one-time-secret" role="region" aria-label={label}>
      <p className="one-time-warning">
        <strong>Copy it now. You will not see this again.</strong> If you lose it, turn it off and create a new one.
      </p>
      <CopyField value={value} label={label} id={id} />
      {onDone && (
        <button type="button" className="btn btn-sm one-time-done" onClick={onDone}>I have copied it</button>
      )}
    </div>
  );
}
