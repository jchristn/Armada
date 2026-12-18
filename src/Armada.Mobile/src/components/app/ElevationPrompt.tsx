import { useEffect, useRef, useState, type ReactNode } from 'react';
import { KeyboardAvoidingView, Modal, Platform, StyleSheet, View } from 'react-native';
import { FullWindowOverlay } from 'react-native-screens';
import { configureClient, ELEVATION_REQUIRED_CODE, PERSON_ONLY_CODE, type ElevationAnswer, type PasswordFailure } from 'armada-ai-client';
import { useAuth } from '../../auth/AuthContext';
import { deleteElevationSecret, readElevationSecret } from '../../auth/savedCredentials';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import { AppText, Button, TextField } from '../ui';
import { MODAL_ORIENTATIONS } from '../ui/modalOrientations';

interface Question {
  failure: PasswordFailure | null;
  answer: (proof: ElevationAnswer | null) => void;
}

/**
 * Proves that the person is present when the Admiral refuses an act until they do: the device's biometric check releases the
 * secret that was registered at sign-in, and without one (no biometrics, a token of an older sign-in, a cancelled check)
 * a dialog asks for the password. The shared client asks once for requests refused together, keeps the proof in memory
 * and sends the act again. A 1.x Admiral never asks.
 */
export function ElevationPrompt() {
  const { t } = useLocale();
  const { colors } = useTheme();
  const { activeProfile } = useAuth();
  const profileId = useRef<string | null>(null);
  useEffect(() => { profileId.current = activeProfile?.id ?? null; }, [activeProfile?.id]);
  const [question, setQuestion] = useState<Question | null>(null);
  const [password, setPassword] = useState('');
  const words = useRef(t);
  const pending = useRef<Question | null>(null);
  useEffect(() => { words.current = t; }, [t]);

  useEffect(() => {
    let mounted = true;
    let offeredSecret = false;
    async function ask(failure: PasswordFailure | null): Promise<ElevationAnswer | null> {
      const id = profileId.current;
      let told = failure;
      if (failure === null) {
        const read = id ? await readElevationSecret(id, words.current('Confirm that it is you')) : null;
        if (!mounted) return null;
        offeredSecret = read?.status === 'ok';
        if (read?.status === 'ok') return { elevationSecret: read.credentials.secret };
      } else if (offeredSecret) {
        // The session does not know the secret: ask for the password, which was not typed yet, so it is not wrong either.
        offeredSecret = false;
        if (failure === 'wrong') {
          told = null;
          if (id) await deleteElevationSecret(id);
        }
      }
      if (!mounted) return null;
      return new Promise((resolve) => {
        const next = { failure: told, answer: resolve };
        pending.current = next;
        setPassword('');
        setQuestion(next);
      });
    }
    configureClient({
      askPassword: ask,
      refusalMessage: (code) => {
        if (code === PERSON_ONLY_CODE) return words.current('Only a signed-in person can do this. Sign in with your email and password, then try again.');
        if (code === ELEVATION_REQUIRED_CODE) return words.current('Nothing was changed. This needs proof that it is you.');
        return null;
      },
    });
    return () => {
      mounted = false;
      configureClient({ askPassword: null, refusalMessage: null });
      // The session ended while the question was open: let the waiting request go.
      pending.current?.answer(null);
      pending.current = null;
    };
  }, []);

  function finish(value: string | null) {
    question?.answer(value);
    pending.current = null;
    setQuestion(null);
    setPassword('');
  }

  if (!question) return null;
  return (
    <AboveEverything onRequestClose={() => finish(null)}>
      <KeyboardAvoidingView behavior="padding" style={[styles.host, { backgroundColor: colors.overlay }]}>
        <View testID="elevation" accessibilityViewIsModal style={[styles.card, { backgroundColor: colors.surfaceRaised, borderColor: colors.border }]}>
          <AppText variant="heading" accessibilityRole="header">{t('Enter your password again')}</AppText>
          <AppText muted>{t('This act needs proof that you are present. You are asked again after a while without such an act.')}</AppText>
          {question.failure ? (
            <AppText color="danger" accessibilityRole="alert" testID="elevation-error">
              {question.failure === 'locked' ? t('Too many failed sign-in attempts. Wait a few minutes and try again.') : t('The password is not right.')}
            </AppText>
          ) : null}
          <TextField
            testID="elevation-password"
            label={t('Password')}
            value={password}
            onChangeText={setPassword}
            secret
            textContentType="password"
            autoComplete="current-password"
            revealLabel={t('Show password')}
            hideLabel={t('Hide password')}
            returnKeyType="go"
            onSubmitEditing={() => { if (password) finish(password); }}
          />
          <View style={styles.actions}>
            <Button testID="elevation-cancel" label={t('Cancel')} variant="ghost" onPress={() => finish(null)} />
            <Button testID="elevation-continue" label={t('Continue')} onPress={() => finish(password)} disabled={!password} />
          </View>
        </View>
      </KeyboardAvoidingView>
    </AboveEverything>
  );
}

/**
 * Above an open form sheet too, since the act often starts in one. iOS refuses a second Modal from the root while one is
 * open, so there the overlay sits on the window itself; Android stacks modals.
 */
function AboveEverything({ children, onRequestClose }: { children: ReactNode; onRequestClose: () => void }) {
  if (Platform.OS === 'ios') return <FullWindowOverlay>{children}</FullWindowOverlay>;
  return (
    <Modal visible transparent animationType="none" statusBarTranslucent navigationBarTranslucent supportedOrientations={MODAL_ORIENTATIONS} onRequestClose={onRequestClose}>
      {children}
    </Modal>
  );
}

const styles = StyleSheet.create({
  host: { flex: 1, alignItems: 'center', justifyContent: 'center', padding: spacing.xl },
  card: { width: '100%', maxWidth: 480, borderRadius: radius.lg, borderWidth: StyleSheet.hairlineWidth, padding: spacing.xl, gap: spacing.md },
  actions: { flexDirection: 'row', justifyContent: 'flex-end', flexWrap: 'wrap', gap: spacing.sm },
});
