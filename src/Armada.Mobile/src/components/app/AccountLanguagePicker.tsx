import { useState } from 'react';
import { localeOptionLabel } from '@dashboard/i18n/catalog';
import { ACCOUNT_LANGUAGE_HELP, ACCOUNT_LANGUAGE_LABEL, ACCOUNT_LANGUAGE_NONE, saveAccountLanguage } from '@dashboard/lib/accountLanguage';
import { useAuth } from '../../auth/AuthContext';
import { useLegacyServer } from '../../contract/legacy/server';
import { useLocale } from '../../i18n/LocaleContext';
import { BottomSheet, Icon, ListRow, Section } from '../ui';

/** The signed-in person's language on the connected server: what employees write to them in. Hidden when signed out, and on a 1.x Admiral, which has none. */
export function AccountLanguagePicker() {
  const { user, refresh } = useAuth();
  const { supportedLocales, t } = useLocale();
  const [open, setOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const legacy = useLegacyServer();
  const account = user?.user;
  if (!account || legacy) return null;
  const current = supportedLocales.find((item) => item.code === account.locale);

  async function choose(code: string) {
    setOpen(false);
    setError(null);
    try {
      await saveAccountLanguage(account!, code);
      await refresh();
    } catch (err) {
      setError(err instanceof Error ? err.message : t('Save failed.'));
    }
  }

  return (
    <Section title={t(ACCOUNT_LANGUAGE_LABEL)} footer={error ?? t(ACCOUNT_LANGUAGE_HELP)}>
      <ListRow
        testID="account-language"
        icon="chatbubble-outline"
        title={t(ACCOUNT_LANGUAGE_LABEL)}
        subtitle={current ? localeOptionLabel(current) : t(ACCOUNT_LANGUAGE_NONE)}
        onPress={() => setOpen(true)}
      />
      <BottomSheet open={open} title={t(ACCOUNT_LANGUAGE_LABEL)} onClose={() => setOpen(false)} closeLabel={t('Close')} testID="account-language-sheet">
        <ListRow testID="account-language-none" title={t(ACCOUNT_LANGUAGE_NONE)} selected={!current} onPress={() => void choose('')} />
        {supportedLocales.map((item) => (
          <ListRow
            key={item.code}
            testID={`account-language-${item.code}`}
            title={localeOptionLabel(item)}
            subtitle={item.label}
            selected={item.code === account.locale}
            accessory={item.code === account.locale ? <Icon name="checkmark" color="primary" /> : null}
            onPress={() => void choose(item.code)}
          />
        ))}
      </BottomSheet>
    </Section>
  );
}
