import { useLocale } from '../../context/LocaleContext';
import { MAX_ARCHITECT_SLICES_TIP } from '../../lib/sliceCap';

interface MaxArchitectSlicesFieldProps {
  value: string;
  onChange: (value: string) => void;
}

/** Input for a pipeline's Architect slice cap (R17-5.2), shared by the create and edit forms. */
export default function MaxArchitectSlicesField({ value, onChange }: MaxArchitectSlicesFieldProps) {
  const { t } = useLocale();
  return (
    <label title={t(MAX_ARCHITECT_SLICES_TIP)}>{t('Architect slice cap')}
      <input
        type="number"
        min={0}
        max={50}
        aria-label={t('Architect slice cap')}
        title={t(MAX_ARCHITECT_SLICES_TIP)}
        placeholder={t('Size probe decides')}
        value={value}
        onChange={e => onChange(e.target.value)}
      />
    </label>
  );
}
