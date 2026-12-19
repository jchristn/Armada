import { Link } from 'react-router-dom';
import { useIsMember } from '../../context/MemberContext';
import { useLocale } from '../../context/LocaleContext';

/** The lists that hold only a member's own records, so that an empty one does not read as an empty organization. */
const OWN_LISTS = /^\/(missions|vessels|captains|delivery)\/?$/;

/**
 * Tells a person without administrator rights why a list is short and has no buttons, and what to do instead. With
 * `start` it stands in for a page that starts work by hand.
 */
export default function MemberNote({ path, start = false }: { path?: string; start?: boolean }) {
  const { t } = useLocale();
  if (!useIsMember() || !(start || OWN_LISTS.test(path ?? ''))) return null;
  return (
    <div className="alert alert-info" role="note" style={{ marginBottom: 12 }}>
      {start
        ? t('Only an administrator of your tenant starts work from here. Ask an executive: it starts the work for you.')
        : t('You see only what is yours here. Administrators of your tenant see everything, set up vessels and captains, and manage work by hand.')}
      {' '}<Link to="/executives">{t('Ask an executive')}</Link>
    </div>
  );
}
