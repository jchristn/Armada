import { useState } from 'react';
import { getLocaleMeta, localeOptionLabel, PSEUDO_LOCALE } from '@dashboard/i18n/catalog';
import { useLocale } from '../../i18n/LocaleContext';
import { AppText, BottomSheet, Icon, ListRow } from '../ui';
import { spacing } from '../../theme/typography';

/**
 * The language row plus its picker sheet; lists every locale the catalog supports (beta locales are labelled). A
 * development build also lists the pseudo-locale, for checking a screen's text and layout.
 */
export function LocalePicker({ testID = 'locale-picker' }: { testID?: string }) {
  const { locale, setLocale, supportedLocales, catalog, needsRestart, t } = useLocale();
  const [open, setOpen] = useState(false);
  const current = getLocaleMeta(locale, catalog);
  const choices = __DEV__ ? [...supportedLocales, getLocaleMeta(PSEUDO_LOCALE, catalog)] : supportedLocales;
  return (
    <>
      <ListRow
        testID={testID}
        icon="language-outline"
        title={t('Language')}
        subtitle={localeOptionLabel(current)}
        onPress={() => setOpen(true)}
      />
      {needsRestart ? <AppText variant="caption" muted style={{ paddingHorizontal: spacing.lg, paddingBottom: spacing.sm }} testID={`${testID}-restart`}>{t('Close the app and open it again to turn the screens around for this language.')}</AppText> : null}
      <BottomSheet open={open} title={t('Language')} onClose={() => setOpen(false)} closeLabel={t('Close')} testID={`${testID}-sheet`}>
        {choices.map((meta) => (
          <ListRow
            key={meta.code}
            testID={`${testID}-${meta.code}`}
            title={localeOptionLabel(meta)}
            subtitle={meta.label}
            selected={meta.code === locale}
            accessory={meta.code === locale ? <Icon name="checkmark" color="primary" /> : null}
            onPress={() => { setLocale(meta.code); setOpen(false); }}
          />
        ))}
      </BottomSheet>
    </>
  );
}
