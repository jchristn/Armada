import type { WorkspaceKind } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { WORKSPACE_KIND_HELP_TEXT, WORKSPACE_KIND_TEXT, WORKSPACE_KINDS } from '../../lib/workspaceKinds';

/** Where the work runs. It decides which other fields a dispatch has. */
export default function WorkspaceKindChoice({ value, onChange, disabled }: { value: WorkspaceKind; onChange: (kind: WorkspaceKind) => void; disabled?: boolean }) {
  const { t } = useLocale();
  return (
    <div className="form-group">
      <div className="form-label-row"><span id="workspace-kind">{t('What does it work on?')}</span></div>
      <div className="segmented" role="radiogroup" aria-labelledby="workspace-kind" aria-describedby="workspace-kind-help">
        {WORKSPACE_KINDS.map((kind) => (
          <label key={kind} className={`segmented-option${value === kind ? ' active' : ''}`}>
            <input type="radio" name="workspace-kind" value={kind} checked={value === kind} disabled={disabled} onChange={() => onChange(kind)} />
            {t(WORKSPACE_KIND_TEXT[kind])}
          </label>
        ))}
      </div>
      <p id="workspace-kind-help" className="text-dim">{t(WORKSPACE_KIND_HELP_TEXT[value])}</p>
    </div>
  );
}
