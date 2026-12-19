import { useId, useState, type KeyboardEvent, type ReactNode } from 'react';
import { useLocale } from '../../context/LocaleContext';
import KindMark, { type FeedbackKind } from '../feedback/KindMark';

interface ApprovalFrameProps {
  /** Already-localized accessible name. */
  name: string;
  /** Already-localized heading: what kind of request this is. */
  label?: string;
  /** A dispute, a question or a stopped piece of work: shown with its own sign, colour and shape instead of the label. */
  kind?: FeedbackKind;
  /** The tool behind it, in small print. */
  tool?: string | null;
  /** Lower-case status, for the color. */
  status: string;
  statusLabel: string;
  statusTitle?: string;
  pending: boolean;
  headerExtra?: ReactNode;
  id?: string;
  highlighted?: boolean;
  compact?: boolean;
  /** A decided card starts closed to its header and `line`; the header opens it. */
  collapsible?: boolean;
  line?: string;
  children: ReactNode;
}

/** The frame that every request for a person's decision shares: what it is, where it stands and the rest below. */
export default function ApprovalFrame({ name, label, kind, tool, status, statusLabel, statusTitle, pending, headerExtra, id, highlighted, compact, collapsible, line, children }: ApprovalFrameProps) {
  const { t } = useLocale();
  const bodyId = useId();
  const canCollapse = !!collapsible && !pending;
  // Open while it waits, closed once it is decided, unless the reader chose otherwise.
  const [toggled, setToggled] = useState<boolean | null>(null);
  const expanded = toggled ?? pending;
  const collapsed = canCollapse && !expanded;
  const toggle = () => setToggled(!expanded);
  const className = ['ask-confirm-card cli-perm-card', `is-${status || 'unknown'}`, kind && `kind-${kind}`, highlighted && 'is-highlighted', compact && 'is-compact', canCollapse && 'is-collapsible', collapsed && 'is-collapsed'].filter(Boolean).join(' ');

  return (
    <div id={id} className={className} role="group" aria-label={name}>
      <div
        className="ask-confirm-header"
        {...(canCollapse ? {
          role: 'button', tabIndex: 0, 'aria-expanded': expanded, 'aria-controls': bodyId, onClick: toggle,
          title: expanded ? t('Close the details of this request.') : t('Show who asked, what for and how it was decided.'),
          onKeyDown: (e: KeyboardEvent<HTMLDivElement>) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); toggle(); } },
        } : {})}
      >
        {canCollapse && <span className="cli-perm-chevron" aria-hidden="true"><svg viewBox="0 0 16 16"><path d="M6 4l4 4-4 4" /></svg></span>}
        {kind ? <KindMark kind={kind} /> : <span className="ask-confirm-label">{label}</span>}
        {tool && <code className="ask-confirm-tool">{tool}</code>}
        <span className="ask-confirm-status"><span className={`tag cli-perm-status is-${status}`} title={statusTitle}>{statusLabel}</span></span>
        {headerExtra}
      </div>
      {collapsed
        ? line && <code className="cli-perm-summary-line" title={line}>{line}</code>
        : <div id={bodyId} className="cli-perm-body">{children}</div>}
    </div>
  );
}
