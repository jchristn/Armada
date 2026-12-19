import type { ReactNode } from 'react';
import { useLocale } from '../../context/LocaleContext';
import './Chat.css';

interface ChatStepProps {
  /** Already-localized title. */
  title: string;
  state: 'done' | 'open' | 'later';
  /** Already-localized; stands behind the title of a step that is done. */
  note?: string | null;
  /** Heading level: 4 inside a card with its own heading. */
  level?: 3 | 4;
  children?: ReactNode;
}

/** One step of a setup in an ordered list with the class chat-steps. Only the open one shows what to do. */
export default function ChatStep({ title, state, note, level = 4, children }: ChatStepProps) {
  const { t } = useLocale();
  const Heading = level === 3 ? 'h3' : 'h4';
  return (
    <li className={`is-${state}`} aria-current={state === 'open' ? 'step' : undefined}>
      <div>
        <Heading>{title}{state === 'done' && <span className="text-dim"> {note ?? t('Done')}</span>}</Heading>
        {state === 'open' && <div className="chat-step-body">{children}</div>}
      </div>
    </li>
  );
}
