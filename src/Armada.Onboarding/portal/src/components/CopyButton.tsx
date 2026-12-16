import { useState } from 'react';

interface CopyButtonProps {
  value: string;
  /** Accessible name, for example "Copy Admiral URL". */
  label?: string;
}

export function CopyButton({ value, label = 'Copy' }: CopyButtonProps) {
  const [state, setState] = useState<'idle' | 'copied' | 'failed'>('idle');

  async function copy() {
    try {
      await navigator.clipboard.writeText(value);
      setState('copied');
    } catch {
      setState('failed');
    }
    window.setTimeout(() => setState('idle'), 2000);
  }

  return (
    <button type="button" className="btn btn-sm" onClick={copy} aria-label={label}>
      {state === 'copied' ? 'Copied' : state === 'failed' ? 'Copy failed' : 'Copy'}
      <span className="sr-only" aria-live="polite">{state === 'copied' ? 'Copied to the clipboard' : ''}</span>
    </button>
  );
}

/** A read-only value in a fixed-width font with a copy button. */
export function CopyField({ value, label, id }: { value: string; label: string; id: string }) {
  return (
    <div className="copy-field">
      <label htmlFor={id} className="sr-only">{label}</label>
      <input id={id} className="mono" readOnly value={value} onFocus={(e) => e.currentTarget.select()} />
      <CopyButton value={value} label={`Copy ${label}`} />
    </div>
  );
}
