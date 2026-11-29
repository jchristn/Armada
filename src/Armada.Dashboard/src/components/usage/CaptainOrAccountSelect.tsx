import { useEffect, useState } from 'react';
import { getUsageLatest, listCaptains } from '../../api/client';
import { fetchAllPages } from '../../api/paging';
import { useLocale } from '../../context/LocaleContext';
import { usageAccountLabel } from '../../lib/usageAccounts';
import { useRuntimeLoginOptions } from '../../lib/useRuntimeLoginOptions';
import type { Captain, UsageSnapshotView } from '../../types/models';

interface CaptainOrAccountSelectProps {
  captainId: string;
  accountKey: string;
  /** Selects one captain (accountKey cleared), one account (captainId cleared), or neither. */
  onChange: (next: { captainId: string; accountKey: string }) => void;
}

/**
 * The Captain Usage scope picker, shaped like Token Usage's "Captain or model": every captain by name, and every
 * account by the login it runs as (or the host default login), instead of provider, pseudonymous key and host id.
 */
export default function CaptainOrAccountSelect({ captainId, accountKey, onChange }: CaptainOrAccountSelectProps) {
  const { t } = useLocale();
  const { logins, harbors } = useRuntimeLoginOptions();
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [accounts, setAccounts] = useState<UsageSnapshotView[]>([]);

  useEffect(() => {
    let live = true;
    void fetchAllPages((pageNumber, pageSize) => listCaptains({ pageNumber, pageSize }), { maxPages: 20 })
      .then((result) => { if (live) setCaptains(result.objects ?? []); }).catch(() => {});
    void fetchAllPages((pageNumber, pageSize) => getUsageLatest({ pageNumber, pageSize }), { maxPages: 20 })
      .then((result) => { if (live) setAccounts(result.objects ?? []); }).catch(() => {});
    return () => { live = false; };
  }, []);

  const accountOptions = new Map<string, string>();
  for (const row of accounts) {
    if (row.accountKey && !accountOptions.has(row.accountKey)) accountOptions.set(row.accountKey, usageAccountLabel(row, logins, harbors, t));
  }
  if (accountKey && !accountOptions.has(accountKey)) accountOptions.set(accountKey, usageAccountLabel({ accountKey }, logins, harbors, t));
  const captainOptions = captainId && !captains.some((c) => c.id === captainId) ? [...captains, { id: captainId, name: captainId } as Captain] : captains;
  const value = captainId ? `captain:${captainId}` : accountKey ? `account:${accountKey}` : '';
  const title = t('Show usage for every account, one captain, or one account (the login a captain runs as). Applies to both panels and the Account Limits table.');

  return (
    <label className="usage-filter-field" title={title}>
      <span>{t('Captain or account')}</span>
      <select
        className="filter-select"
        value={value}
        title={title}
        onChange={(e) => {
          const next = e.target.value;
          if (next.startsWith('captain:')) onChange({ captainId: next.slice(8), accountKey: '' });
          else if (next.startsWith('account:')) onChange({ captainId: '', accountKey: next.slice(8) });
          else onChange({ captainId: '', accountKey: '' });
        }}
      >
        <option value="">{t('All captains and accounts')}</option>
        {captainOptions.length > 0 && (
          <optgroup label={t('Captains')}>
            {[...captainOptions].sort((a, b) => (a.name || a.id).localeCompare(b.name || b.id)).map((c) => <option key={c.id} value={`captain:${c.id}`}>{c.name || c.id}</option>)}
          </optgroup>
        )}
        {accountOptions.size > 0 && (
          <optgroup label={t('Accounts')}>
            {[...accountOptions].sort((a, b) => a[1].localeCompare(b[1])).map(([key, label]) => <option key={key} value={`account:${key}`}>{label}</option>)}
          </optgroup>
        )}
      </select>
    </label>
  );
}
