import { Link } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import { inboxRecordHref } from '../../lib/feedback';

/** For a link to an item that no longer waits: says so, and leads to what became of it. */
export default function AnsweredItemNote({ itemId }: { itemId: string }) {
  const { t } = useLocale();
  const record = inboxRecordHref({ entityId: itemId });
  return <p className="alert alert-info" role="note">{t('What this link points to no longer waits for you. Somebody answered it, or it settled itself.')} {record && <Link to={record}>{t('See what became of it')}</Link>}</p>;
}
