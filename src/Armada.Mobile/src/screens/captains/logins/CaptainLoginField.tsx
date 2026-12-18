import { useRouter, type Href } from 'expo-router';
import { StyleSheet, View } from 'react-native';
import { captainLoginGroups } from '@dashboard/lib/captainLogins';
import { isHarnessRuntime, loginBlocksCaptains, loginIdentity, loginSecondary, runtimeLabel } from '@dashboard/lib/runtimeLogins';
import type { Harbor, RuntimeLogin } from 'armada-ai-client/types/models';
import { AppText, Button, SelectField, type SelectOption } from '../../../components/ui';
import type { Translate } from '../../../i18n/LocaleContext';
import { useLocale } from '../../../i18n/LocaleContext';
import { spacing } from '../../../theme/typography';
import { LoginStatusBadge } from './LoginStatusBadge';
import { loginRoute, loginStatusText } from './loginsModel';

/**
 * The Login picker's options: "Host default login" first, then each login of the runtime, grouped by host (the host is
 * the option's description, so the grouping reads in the list). With `hostId` (the captain's launch host: a Harbor id,
 * or '' for the Admiral host) only that host's logins are offered, since a captain and its login must share a host.
 * The current value when it is a login of another
 * runtime or host so an existing binding is never silently dropped.
 */
export function captainLoginOptions(logins: RuntimeLogin[], runtime: string, harbors: Pick<Harbor, 'id' | 'name'>[], value: string, t: Translate, hostId?: string | null): SelectOption[] {
  const groups = captainLoginGroups(logins, runtime, harbors, t, hostId);
  const options: SelectOption[] = [{ value: '', label: t('Host default login'), description: t('Whatever the host user is signed into, as before 1.6.0.') }];
  for (const group of groups) {
    for (const l of group.logins) {
      const secondary = loginSecondary(l);
      options.push({
        value: l.id,
        label: `${loginIdentity(l)}${secondary ? ` (${secondary})` : ''}`,
        description: [group.label, loginStatusText(l.status, t), l.active ? null : t('Inactive')].filter(Boolean).join(' · '),
      });
    }
  }
  if (value && !options.some((o) => o.value === value)) {
    const known = logins.find((l) => l.id === value);
    options.push({ value, label: `${known ? loginIdentity(known) : value} ${t('(different runtime or host)')}` });
  }
  return options;
}

/**
 * The captain form's Login field (the dashboard's CaptainLoginField): the vendor account the captain runs as, or
 * Host default login. Only logins of the captain's runtime are offered; the chosen login's status shows under the
 * field, with a warning and a way to the login when it keeps captains from running. Renders nothing for runtimes
 * that have no login (API Endpoint).
 */
export function CaptainLoginField({ runtime, hostId, value, onChange, logins, harbors, loading, failed, disabled, testID = 'captain-form-login' }: {
  runtime: string;
  /** The captain's launch host ('' for the Admiral host); undefined offers every host. */
  hostId?: string | null;
  value: string;
  onChange: (loginId: string) => void;
  logins: RuntimeLogin[];
  harbors: Pick<Harbor, 'id' | 'name'>[];
  loading?: boolean;
  failed?: boolean;
  disabled?: boolean;
  testID?: string;
}) {
  const { t } = useLocale();
  const router = useRouter();
  if (!isHarnessRuntime(runtime)) return null;
  const options = captainLoginOptions(logins, runtime, harbors, value, t, hostId);
  const selected = value ? logins.find((l) => l.id === value) ?? null : null;
  const hint = loading
    ? t('Loading logins...')
    : failed
      ? t('Logins could not be loaded. The captain keeps its current login; Host default login is always available.')
      : options.length === 1
        ? t('No {{runtime}} logins yet. Add one on the Logins tab to run this captain as another account.', { runtime: runtimeLabel(runtime) })
        : t('Only logins of this runtime are listed. A captain and its login must be on the same host.');
  return (
    <View>
      <SelectField
        label={t('Login')}
        value={value}
        options={options}
        onChange={onChange}
        placeholder={t('Host default login')}
        closeLabel={t('Close')}
        searchLabel={t('Search logins')}
        hint={hint}
        disabled={disabled || loading}
        testID={testID}
      />
      {selected ? (
        <View style={styles.selected} testID={`${testID}-selected`}>
          <LoginStatusBadge status={selected.status} active={selected.active} />
          {loginBlocksCaptains(selected) ? (
            <>
              <AppText variant="caption" color="warning" accessibilityRole="alert">{t('Captains on this login wait until it is signed in and active.')}</AppText>
              <Button label={t('Fix the login')} variant="ghost" icon="key-outline" onPress={() => router.push(loginRoute(selected.id) as Href)} testID={`${testID}-fix`} />
            </>
          ) : null}
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  selected: { gap: spacing.xs, marginTop: -spacing.sm, marginBottom: spacing.lg },
});
