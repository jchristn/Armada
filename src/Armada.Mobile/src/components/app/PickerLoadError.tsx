import { StyleSheet, View } from 'react-native';
import type { PickerData } from '../../data/usePickerData';
import { useLocale } from '../../i18n/LocaleContext';
import { spacing } from '../../theme/typography';
import { Banner, Button } from '../ui';

/** Above a form whose pickers could not be filled: what went wrong, and a way to read them again. */
export function PickerLoadError({ data, testID = 'picker-load-error' }: { data: PickerData; testID?: string }) {
  const { t } = useLocale();
  if (!data.error) return null;
  return (
    <View style={styles.box}>
      <Banner tone="danger" title={t('Some choices could not be loaded.')} message={data.error} testID={testID} />
      <Button label={t('Retry')} variant="secondary" onPress={data.retry} testID={`${testID}-retry`} />
    </View>
  );
}

const styles = StyleSheet.create({ box: { marginBottom: spacing.md } });
