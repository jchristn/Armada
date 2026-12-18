import type { ReactNode } from 'react';

export interface ApprovalFact {
  key: string;
  /** Already-localized question, such as "Why you". */
  label: string;
  value: ReactNode;
}

/** Who asks, why, and what is missing, one line each. */
export default function ApprovalFacts({ facts }: { facts: ApprovalFact[] }) {
  if (facts.length === 0) return null;
  return (
    <dl className="approval-facts">
      {facts.map((fact) => <div key={fact.key}><dt>{fact.label}</dt><dd>{fact.value}</dd></div>)}
    </dl>
  );
}
