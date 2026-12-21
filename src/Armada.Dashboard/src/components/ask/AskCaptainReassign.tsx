import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { getExecutiveReadiness } from 'armada-ai-client';
import type { Captain, CaptainReadiness } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { captainsByState } from '../../lib/captainReassign';
import { READINESS_POLL_MS } from '../../lib/turnReadiness';

interface AskCaptainReassignProps {
  /** The employee the conversation is with. */
  employeeId: string | null;
  /** The captain the reply waits for, or null for any. It is not offered again. */
  captainId: string | null;
  /** Shown when the server does not say which captains can answer. */
  captains: Captain[];
  /** Moves the reply; null is any free captain. */
  onReassign: (captainId: string | null) => Promise<void>;
  /** The control went away, because the reply started, while the keyboard was in it. */
  onFocusLost: () => void;
}

/** Beside the reason a reply waits: choose another captain for it. The free ones come first, and the first of them is preselected. */
export default function AskCaptainReassign({ employeeId, captainId, captains, onReassign, onFocusLost }: AskCaptainReassignProps) {
  const { t } = useLocale();
  const [read, setRead] = useState<CaptainReadiness[] | null>(null);
  const [picked, setPicked] = useState<string | null>(null);
  const [moving, setMoving] = useState(false);
  const boxRef = useRef<HTMLDivElement>(null);
  const focusLostRef = useRef(onFocusLost);
  focusLostRef.current = onFocusLost;

  // Before the control leaves the page, which would drop the focus.
  useLayoutEffect(() => () => { if (boxRef.current?.contains(document.activeElement)) focusLostRef.current(); }, []);

  useEffect(() => {
    if (!employeeId) return undefined;
    let active = true;
    const load = () => {
      getExecutiveReadiness(employeeId, null, { includeCaptains: true }).then(
        (found) => { if (active) setRead(found?.captains ?? null); },
        () => { /* the last list stays */ },
      );
    };
    load();
    const timer = window.setInterval(load, READINESS_POLL_MS);
    return () => { active = false; window.clearInterval(timer); };
  }, [employeeId]);

  const choices = (read ?? captainsByState(captains)).filter((c) => c.captainId !== captainId);
  if (choices.length === 0 && !captainId) return null;
  const free = choices.find((c) => c.state === 'Ready');
  const offered = (id: string) => (id === '' ? !!captainId : choices.some((c) => c.captainId === id));
  const value = picked !== null && offered(picked) ? picked : free?.captainId ?? (captainId ? '' : choices[0].captainId);

  function label(choice: CaptainReadiness): string {
    const name = choice.captainName || choice.captainId;
    switch (choice.state) {
      case 'Ready': return t('{{name}} - free', { name });
      case 'Paused': return t('{{name}} - paused', { name });
      case 'SignedOut': return t('{{name}} - signed out', { name });
      default: return t('{{name}} - busy', { name });
    }
  }

  async function move() {
    if (moving) return;
    setMoving(true);
    try { await onReassign(value || null); }
    finally { setMoving(false); }
  }

  const help = t('Moves this reply to the captain you choose and tries to start it at once. Later messages in this conversation go to that captain too. You can choose a busy captain; the reply then waits for it.');
  return (
    <div ref={boxRef} className="ask-reassign" data-testid="ask-reassign">
      <select value={value} disabled={moving} onChange={(e) => setPicked(e.target.value)} aria-label={t('Captain for the waiting reply')} title={help}>
        {choices.filter((c) => c.state === 'Ready').map((c) => <option key={c.captainId} value={c.captainId}>{label(c)}</option>)}
        {captainId && <option value="">{t('Any free captain')}</option>}
        {choices.filter((c) => c.state !== 'Ready').map((c) => <option key={c.captainId} value={c.captainId}>{label(c)}</option>)}
      </select>
      <button type="button" className="btn btn-sm" aria-disabled={moving} aria-busy={moving} onClick={() => void move()} title={help}>{t('Change captain')}</button>
    </div>
  );
}
