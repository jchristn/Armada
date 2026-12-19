import { Link } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import type { RecordState } from '../../lib/useRecord';
import { EmptyState, ErrorState, LoadingState } from '../shared/StateBlocks';

interface RecordPlaceholderProps {
  record: Pick<RecordState<unknown>, 'problem' | 'reload'>;
  /** Already-localized: "Finding not found." */
  missing: string;
  backTo: string;
  /** Already-localized name of the list. */
  backLabel: string;
}

/** What a record's page shows while there is no record: loading, not found, or a failure with a retry. */
export default function RecordPlaceholder({ record, missing, backTo, backLabel }: RecordPlaceholderProps) {
  const { t } = useLocale();
  if (record.problem === 'missing') return <EmptyState title={missing} actions={<Link className="btn btn-primary" to={backTo}>{backLabel}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>;
  return record.problem ? <ErrorState message={record.problem} onRetry={() => void record.reload()} /> : <LoadingState />;
}
