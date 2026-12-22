import { useEffect, useRef, useState } from 'react';
import { useLocale } from '../../context/LocaleContext';
import type { Captain, CaptainTarget, RuntimeLogin } from 'armada-ai-client/types/models';
import { buildCaptainTarget, targetDraftError, targetDraftFromTarget, type CaptainTargetDraft } from '../../lib/captainTarget';
import CaptainTargetPicker from './CaptainTargetPicker';
import ModalHeader from '../shared/ModalHeader';

interface StageTargetDialogProps {
  /** Already-translated heading, for example "Stage 2: Judge". */
  stageLabel: string;
  employee: string;
  initial: CaptainTarget | null | undefined;
  captains?: Captain[];
  logins?: RuntimeLogin[];
  saving?: boolean;
  onSave: (target: CaptainTarget | null) => void;
  onCancel: () => void;
}

/**
 * Pin a pipeline stage to a captain target. A mission's own target or a voyage assignment for the stage's employee
 * still wins over it. Warns when the preview finds no captain for the target right now.
 */
export default function StageTargetDialog({ stageLabel, employee, initial, captains, logins, saving = false, onSave, onCancel }: StageTargetDialogProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<CaptainTargetDraft>(() => targetDraftFromTarget(initial));
  const [tried, setTried] = useState(false);
  const [matchesNothing, setMatchesNothing] = useState(false);
  const formRef = useRef<HTMLFormElement | null>(null);

  // Focus starts on the mode the stage already uses, not on the first option (Automatic).
  useEffect(() => {
    const timer = setTimeout(() => formRef.current?.querySelector<HTMLInputElement>('.target-picker-modes input[type=radio]:checked')?.focus(), 0);
    return () => clearTimeout(timer);
  }, []);

  function submit(e: React.FormEvent) {
    e.preventDefault();
    e.stopPropagation();
    if (targetDraftError(draft)) { setTried(true); return; }
    onSave(buildCaptainTarget(draft));
  }

  return (
    <div className="modal-overlay" onClick={onCancel}>
      <form ref={formRef} className="modal stage-target-dialog" role="dialog" aria-modal="true" aria-label={t('Stage target')} onClick={(e) => e.stopPropagation()} onSubmit={submit} style={{ maxWidth: '760px', width: '92%' }}>
        <ModalHeader onClose={onCancel} closeDisabled={saving}><h3>{t('Who runs this stage')}</h3></ModalHeader>
        <p className="text-dim" style={{ marginTop: 0 }}>
          {stageLabel}. {t('A target set on the mission, or a voyage assignment for this employee, still wins over the stage target.')}
        </p>
        <CaptainTargetPicker idPrefix="stage-target" value={draft} onChange={setDraft} employee={employee} captains={captains} logins={logins}
          disabled={saving} showValidation={tried} onMatchesNothing={setMatchesNothing} />
        {matchesNothing && draft.mode !== 'auto' && (
          <div className="alert stage-target-warning" role="status" style={{ marginTop: '0.6rem' }}>
            {t('Target matches nothing right now. Missions of this stage wait (or fall back when Strict is off) until a matching captain exists and is free.')}
          </div>
        )}
        <div className="modal-actions">
          <button type="submit" className="btn btn-primary" disabled={saving} title={t('Save this stage target. Missions created after saving use it; running ones keep theirs.')}>{saving ? t('Saving...') : t('Save')}</button>
          <button type="button" className="btn" onClick={onCancel} disabled={saving}>{t('Cancel')}</button>
        </div>
      </form>
    </div>
  );
}
