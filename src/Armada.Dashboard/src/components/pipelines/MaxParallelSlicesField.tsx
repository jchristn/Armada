import { useLocale } from '../../context/LocaleContext';
import { MAX_PARALLEL_SLICES_MAX, MAX_PARALLEL_SLICES_TIP } from '../../lib/parallelSlices';

interface MaxParallelSlicesFieldProps {
  value: string;
  onChange: (value: string) => void;
}

/** Input for a pipeline's parallel slice limit (R17-5.14), shared by the create and edit forms. */
export default function MaxParallelSlicesField({ value, onChange }: MaxParallelSlicesFieldProps) {
  const { t } = useLocale();
  return (
    <label title={t(MAX_PARALLEL_SLICES_TIP)}>{t('Parallel slices')}
      <input
        type="number"
        min={0}
        max={MAX_PARALLEL_SLICES_MAX}
        aria-label={t('Parallel slices')}
        title={t(MAX_PARALLEL_SLICES_TIP)}
        placeholder={t('Server setting')}
        value={value}
        onChange={e => onChange(e.target.value)}
      />
    </label>
  );
}
