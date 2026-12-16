import type { ReactNode } from 'react';

interface AlertProps {
  tone?: 'error' | 'warning' | 'success' | 'info';
  children: ReactNode;
}

/** A message box. Errors are announced at once; the others politely. */
export function Alert({ tone = 'info', children }: AlertProps) {
  return (
    <div className={`alert alert-${tone}`} role={tone === 'error' ? 'alert' : 'status'}>
      {children}
    </div>
  );
}

export function Loading({ label = 'Loading' }: { label?: string }) {
  return <p className="loading" role="status">{label}...</p>;
}
