import { useEffect, useMemo, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import type { RuntimeLoginSignIn } from 'armada-ai-client/types/models';
import { HOST_PLATFORM_LABELS, SHELL_LABELS, orderSignInCommands, signInHints } from '@dashboard/lib/runtimeLogins';
import { AppText, Banner, Button, CodeBlock, SegmentedControl } from '../../../components/ui';
import { useLocale } from '../../../i18n/LocaleContext';
import { useNotifications } from '../../../notifications/NotificationContext';
import { copyText } from '../../../platform/shareText';
import { spacing } from '../../../theme/typography';

/** How long a copy control shows its success state. */
const COPIED_MS = 2000;

/**
 * The command that signs a login in on its host (the dashboard's SignInCommands): one choice per shell with the host
 * platform's preferred shell first, Copy command, the login directory with Copy directory, the server's notes and
 * the harness's own guidance. Armada never runs the command; the phone only copies it.
 */
export function SignInCommandsView({ signIn, runtime, testID = 'login-signin' }: { signIn: RuntimeLoginSignIn; runtime: string; testID?: string }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const commands = useMemo(() => orderSignInCommands(signIn.commands, signIn.hostPlatform), [signIn]);
  const [shell, setShell] = useState<string>(commands[0]?.shell ?? '');
  const current = commands.find((c) => c.shell === shell) ?? commands[0];
  const hints = [...signInHints(runtime).map((h) => t(h)), ...signIn.notes];

  // A copy control shows a checkmark and "Copied" for a moment after a successful copy, then returns to Copy.
  const [copied, setCopied] = useState<'command' | 'directory' | null>(null);
  useEffect(() => {
    if (!copied) return undefined;
    const timer = setTimeout(() => setCopied(null), COPIED_MS);
    return () => clearTimeout(timer);
  }, [copied]);

  async function copy(text: string, done: string, which: 'command' | 'directory') {
    try {
      await copyText(text);
      setCopied(which);
      pushToast('success', done);
    } catch {
      pushToast('error', t('Copy failed.'));
    }
  }

  return (
    <View style={styles.wrap} testID={testID}>
      <AppText muted>
        {t('Run this in a terminal on the login\'s host ({{platform}}), finish the sign-in, then verify.', { platform: t(HOST_PLATFORM_LABELS[signIn.hostPlatform] ?? signIn.hostPlatform) })}
      </AppText>
      {commands.length === 0 ? (
        <Banner tone="danger" title={t('The host returned no sign-in command for this harness. Sign in with the harness\'s own command in the directory below, then verify.')} testID={`${testID}-none`} />
      ) : (
        <>
          {commands.length > 1 ? (
            <SegmentedControl
              label={t('Shell')}
              value={current.shell}
              onChange={setShell}
              options={commands.map((c) => ({ value: c.shell, label: SHELL_LABELS[c.shell] ?? c.shell, testID: `${testID}-shell-${c.shell}` }))}
            />
          ) : null}
          <CodeBlock text={current.command} testID={`${testID}-command`} accessibilityLabel={t('Sign-in command for {{shell}}: {{command}}', { shell: SHELL_LABELS[current.shell] ?? current.shell, command: current.command })} />
          <Button label={copied === 'command' ? t('Copied') : t('Copy command')} icon={copied === 'command' ? 'checkmark' : 'copy-outline'} variant="secondary" onPress={() => void copy(current.command, t('Command copied.'), 'command')} testID={`${testID}-copy`} />
        </>
      )}
      {signIn.configDirectory ? (
        <View style={styles.dir}>
          <AppText variant="caption" muted>{t('Login directory')}</AppText>
          <AppText variant="mono" selectable testID={`${testID}-directory`}>{signIn.configDirectory}</AppText>
          <Button label={copied === 'directory' ? t('Copied') : t('Copy directory')} icon={copied === 'directory' ? 'checkmark' : 'copy-outline'} variant="ghost" onPress={() => void copy(signIn.configDirectory!, t('Directory copied.'), 'directory')} testID={`${testID}-copy-directory`} />
        </View>
      ) : null}
      {hints.map((hint) => <AppText key={hint} variant="caption" muted>{`• ${hint}`}</AppText>)}
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: { gap: spacing.sm },
  dir: { gap: spacing.xs },
});
