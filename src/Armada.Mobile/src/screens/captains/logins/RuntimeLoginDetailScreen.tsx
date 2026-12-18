import { Stack, useRouter, type Href } from 'expo-router';
import { useCallback, useEffect, useState } from 'react';
import { RefreshControl, StyleSheet, View } from 'react-native';
import {
  drainRuntimeLogin, getRuntimeLogin, getRuntimeLoginSignIn, getRuntimeLoginUsage, isApiStatus, listHarbors, listRuntimeLoginCaptains,
  updateRuntimeLogin, verifyRuntimeLogin,
} from 'armada-ai-client';
import {
  HOST_PLATFORM_LABELS, LOGIN_ATTENTION_TEXT, LOGIN_MODE_HINT, LOGIN_MODE_TEXT, loginAttention, loginFailureText, loginHostLabel, loginIdentity, loginSecondary,
  loginUsageHeadline, runtimeLabel, runtimeLoginErrorDetail,
} from '@dashboard/lib/runtimeLogins';
import { accountMismatch } from '@dashboard/lib/loginsTab';
import type { Captain, Harbor, RuntimeLogin, RuntimeLoginSignIn, RuntimeLoginUsage } from 'armada-ai-client/types/models';
import { sessionFor } from '../../../api/serverSession';
import { useAuth } from '../../../auth/AuthContext';
import { statusTone } from '../../../components/ask/statusTone';
import { JsonSheet } from '../../../components/app/JsonSheet';
import { AppText, Banner, Button, ConfirmDialog, KeyValueRow, ListRow, Screen, Section, StatusBadge } from '../../../components/ui';
import { Disclosure } from '../../../components/ui/Disclosure';
import { useLiveRefresh } from '../../../data/useLiveRefresh';
import { useQuery } from '../../../data/useQuery';
import { useLocale } from '../../../i18n/LocaleContext';
import { useNotifications } from '../../../notifications/NotificationContext';
import { copyText } from '../../../platform/shareText';
import { useTheme } from '../../../theme/ThemeContext';
import { spacing } from '../../../theme/typography';
import { DetailActions, DetailState } from '../../operations/w24/DetailParts';
import { ApiKeySheet } from './ApiKeySheet';
import { LoginStatusBadge } from './LoginStatusBadge';
import { LoginUsageBars } from './LoginUsageBars';
import { SignInCommandsView } from './SignInCommandsView';
import { LOGINS_TAB_ROUTE, loginErrorText, loginNeedsSignIn, loginStatusText } from './loginsModel';
import { openRuntimeLoginTerminal, UNSUPPORTED_ON_HOST_CODE, type RuntimeLoginDrainOutcome } from './loginsMobile';

const RENEWAL_TEXT: Record<string, string> = {
  NotNeeded: 'Not needed',
  Renewed: 'Renewed',
  InUse: 'Skipped: a mission was running',
  Rejected: 'Rejected: sign in again',
  Failed: 'Failed',
};

interface LoginDetailData {
  login: RuntimeLogin;
  harbors: Harbor[];
}

export interface RuntimeLoginDetailScreenProps {
  id: string;
  /** Beside the list on tablets: no header of its own; `onRemoved` returns to the list. */
  embedded?: boolean;
  onRemoved?: () => void;
}

/**
 * One runtime login (the dashboard's RuntimeLoginDetail, /captains/logins/:id): the account as the heading, harness
 * and host, status with what to do when it needs attention, Verify (re-probes on the host), Drain or Activate, the
 * sign-in command for each shell with Copy (tenant administrators; Armada never runs it), the API key preview with
 * Set API key for API key logins (write-only), the five-hour and weekly usage, every field of the record, and the
 * captains that run as it. Live on login and captain events.
 */
export function RuntimeLoginDetailScreen({ id, embedded }: RuntimeLoginDetailScreenProps) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { colors } = useTheme();
  const router = useRouter();
  const { pushToast } = useNotifications();
  const { isTenantAdmin, activeProfile, sessionToken, proxyToken } = useAuth();
  const canWrite = !!isTenantAdmin;
  const [verifying, setVerifying] = useState(false);
  const [busy, setBusy] = useState(false);
  const [confirmDrain, setConfirmDrain] = useState(false);
  const [actionError, setActionError] = useState('');
  const [json, setJson] = useState(false);
  const [keyOpen, setKeyOpen] = useState(false);
  const [signIn, setSignIn] = useState<RuntimeLoginSignIn | null>(null);
  const [signInError, setSignInError] = useState('');
  const [signInOpen, setSignInOpen] = useState<boolean | null>(null);
  const [opening, setOpening] = useState(false);
  const [terminalNote, setTerminalNote] = useState<{ tone: 'info' | 'warning'; title: string; message?: string } | null>(null);

  const query = useQuery<LoginDetailData>(async () => {
    const [login, harbors] = await Promise.all([getRuntimeLogin(id), listHarbors().catch(() => [] as Harbor[])]);
    return { login, harbors: harbors ?? [] };
  }, [id], t('Failed to load the login.'));
  const usage = useQuery<RuntimeLoginUsage>(() => getRuntimeLoginUsage(id), [id], t('Usage could not be loaded'));
  const captains = useQuery(() => listRuntimeLoginCaptains(id, { maxResults: 25 }), [id], t('Failed to load captains.'));
  useLiveRefresh(['login.', 'captain.', 'usage.'], () => { void query.reload(); void usage.reload(); void captains.reload(); });

  const login = query.data?.login ?? null;
  // A sign-in that ends soon needs the same fix before it ends: renewal refreshes the access token, not the sign-in.
  const needsSignIn = !!login && (loginNeedsSignIn(login) || (login.mode === 'ConfigDirectory' && loginAttention(login) === 'expiring'));
  const showSignIn = canWrite && !!login && login.mode !== 'ApiKey';
  // Open by default while the login needs signing in; the operator can still fold it away.
  const signInWanted = showSignIn && (signInOpen ?? needsSignIn);

  const loadSignIn = useCallback(async () => {
    setSignInError('');
    try { setSignIn(await getRuntimeLoginSignIn(id)); } catch (err: unknown) { setSignIn(null); setSignInError(loginFailureText(err, t('Failed to load the sign-in command.'), t)); }
  }, [id, t]);
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- the sign-in command is read once it is shown
    if (signInWanted && !signIn) void loadSignIn();
  }, [signInWanted, signIn, loadSignIn]);

  const header = embedded ? null : <Stack.Screen options={{ title: login ? loginIdentity(login) : t('Login') }} />;
  if (!login) {
    const missing = !query.loading && isApiStatus(query.failure, 404);
    return (
      <View style={styles.fill} testID="login-detail">
        {header}
        {missing ? (
          <View style={styles.pad}>
            <Banner tone="warning" title={t('Login not found')} message={t('This login does not exist or belongs to another tenant.')} testID="login-detail-missing" />
            <Button label={t('Back to Logins')} variant="ghost" icon="arrow-back" onPress={() => router.replace(LOGINS_TAB_ROUTE as Href)} />
          </View>
        ) : (
          <DetailState loading={query.loading} error={query.error} missing={false} missingTitle={t('Login not found')}
            onRetry={() => void query.refresh()} onBack={embedded ? undefined : () => router.back()} backLabel={t('Back')} />
        )}
      </View>
    );
  }

  const harbors = query.data?.harbors ?? [];
  const identity = loginIdentity(login);
  const secondary = loginSecondary(login);
  const host = loginHostLabel(login.harborId, harbors, t, login.hostName);
  const attention = loginAttention(login);
  const headline = usage.data ? loginUsageHeadline(usage.data.snapshots, login.mode) : null;
  const bound: Captain[] = captains.data?.objects ?? [];
  const when = (utc: string | null | undefined, never: string) => (utc ? `${formatRelativeTime(utc)} (${formatDateTime(utc)})` : never);

  async function verify() {
    if (!login) return;
    setVerifying(true);
    setActionError('');
    try {
      const result = await verifyRuntimeLogin(login.id);
      pushToast(result.status === 'SignedIn' ? 'success' : 'warning', t('{{name}}: {{status}}', { name: loginIdentity(result), status: loginStatusText(result.status, t) }));
      query.setData((d) => (d ? { ...d, login: result } : d));
      void usage.reload();
    } catch (err: unknown) {
      setActionError(loginFailureText(err, t('Verify failed.'), t));
    } finally {
      setVerifying(false);
    }
  }

  async function toggleActive() {
    if (!login) return;
    setBusy(true);
    setActionError('');
    try {
      if (login.active) {
        const result: RuntimeLoginDrainOutcome = await drainRuntimeLogin(login.id);
        const running = result.runningMissionCount ?? result.runningMissionIds.length;
        pushToast('warning', result.changed === false
          ? t('The login was already drained. Missions still running: {{count}}.', { count: running })
          : t('Drained. No new missions start on it. Missions still running: {{count}}.', { count: running }));
        query.setData((d) => (d ? { ...d, login: { ...d.login, active: false } } : d));
      } else {
        const saved = await updateRuntimeLogin(login.id, { active: true });
        pushToast('success', t('{{name}} is active again.', { name: identity }));
        query.setData((d) => (d ? { ...d, login: saved } : d));
      }
    } catch (err: unknown) {
      setActionError(loginFailureText(err, login.active ? t('Drain failed.') : t('Save failed.'), t));
    } finally {
      setBusy(false);
    }
  }

  async function openTerminal() {
    if (!login || !activeProfile || !sessionToken) return;
    setOpening(true);
    setTerminalNote(null);
    try {
      const result = await openRuntimeLoginTerminal(sessionFor(activeProfile, sessionToken, proxyToken), login.id);
      setTerminalNote(result.opened
        ? { tone: 'info', title: t('A terminal opened on the host. Finish the sign-in there, then verify.') }
        : { tone: 'warning', title: t('No terminal opened. Run the command yourself.'), message: result.message ?? undefined });
    } catch (err: unknown) {
      setTerminalNote(runtimeLoginErrorDetail(err)?.code === UNSUPPORTED_ON_HOST_CODE
        ? { tone: 'warning', title: t('This host cannot open a terminal. Copy the command instead.') }
        : { tone: 'warning', title: loginErrorText(err, t('No terminal opened. Run the command yourself.'), t) });
    } finally {
      setOpening(false);
    }
  }

  async function copyId() {
    try { await copyText(login!.id); pushToast('success', t('Copied.')); } catch { pushToast('error', t('Copy failed.')); }
  }

  return (
    <Screen testID="login-detail" refreshControl={<RefreshControl refreshing={query.refreshing} onRefresh={() => { void query.refresh(); void usage.reload(); void captains.reload(); }} tintColor={colors.primary} />}>
      {header}
      <View style={styles.head}>
        <AppText variant="heading" accessibilityRole="header" selectable testID="login-detail-identity">{identity}</AppText>
        {secondary ? <AppText muted>{secondary}</AppText> : null}
        <AppText muted>{t('{{runtime}} login on {{host}}', { runtime: runtimeLabel(login.runtime), host })}</AppText>
        <View style={styles.badges}>
          <LoginStatusBadge status={login.status} active={login.active} testID="login-detail-status" />
          {login.accountPlan ? <StatusBadge label={login.accountPlan} tone="info" /> : null}
        </View>
      </View>

      {attention || login.status === 'Unverified' ? (
        <Banner
          tone={attention === 'expiring' || attention === 'renewalFailing' || (!attention && login.status === 'Unverified') ? 'warning' : 'danger'}
          title={!attention ? t('Never verified: Armada has not confirmed this login yet.') : t(LOGIN_ATTENTION_TEXT[attention])}
          message={[
            login.statusDetail,
            attention === 'expiring' && login.loginExpiresUtc ? t('Expires {{time}}.', { time: formatDateTime(login.loginExpiresUtc) }) : null,
            attention === 'expiring' ? t('Renewing the access token does not extend it. Sign in again before then to keep its captains running.') : null,
            canWrite ? null : t('Ask a tenant administrator to sign it in again.'),
          ].filter(Boolean).join(' ') || undefined}
          testID="login-detail-attention"
        />
      ) : null}
      {accountMismatch(login) ? (
        <Banner tone="danger" title={t('The account {{account}} does not match the login name {{name}}. If you signed in to the wrong account in the browser, sign out there and run the sign-in command again.', { account: login.accountEmail ?? '', name: login.name })} testID="login-detail-mismatch" />
      ) : null}
      {actionError ? <Banner tone="danger" title={actionError} testID="login-detail-error" onDismiss={() => setActionError('')} dismissLabel={t('Dismiss')} /> : null}
      {verifying ? <AppText muted accessibilityLiveRegion="polite" style={styles.pad}>{t('Checking the login on its host. This can take up to a minute on a slow CLI.')}</AppText> : null}

      <DetailActions>
        {canWrite ? (
          <Button label={verifying ? t('Verifying...') : t('Verify')} icon="checkmark-circle-outline" busy={verifying} onPress={() => void verify()}
            accessibilityHint={t('Check the login on its host now and record the account it reports.')} testID="login-verify" />
        ) : null}
        {canWrite ? (
          <Button label={login.active ? t('Drain') : t('Activate')} variant="secondary" icon={login.active ? 'pause-circle-outline' : 'play-circle-outline'} busy={busy}
            onPress={() => (login.active ? setConfirmDrain(true) : void toggleActive())}
            accessibilityHint={login.active ? t('Stop new missions on this login. Running missions finish first.') : t('Let new missions start on this login again.')} testID="login-toggle-active" />
        ) : null}
        {canWrite && login.mode === 'ApiKey' ? (
          <Button label={t('Set API key')} variant="secondary" icon="key-outline" onPress={() => setKeyOpen(true)} testID="login-set-key" />
        ) : null}
        <Button label={t('View JSON')} variant="ghost" icon="code-outline" onPress={() => setJson(true)} testID="login-json" />
      </DetailActions>

      {showSignIn ? (
        <View style={styles.pad}>
          <Disclosure title={t('Sign-in command')} open={signInWanted} onToggle={setSignInOpen} testID="login-signin-disclosure">
            {signIn?.canOpenTerminal ? (
              <Button label={t('Open sign-in terminal')} icon="terminal-outline" variant="secondary" busy={opening} onPress={() => void openTerminal()}
                testID="login-open-terminal" />
            ) : null}
            {terminalNote ? <Banner tone={terminalNote.tone} title={terminalNote.title} message={terminalNote.message} testID="login-open-terminal-result" /> : null}
            {signIn ? <SignInCommandsView signIn={signIn} runtime={login.runtime} />
              : signInError ? <Banner tone="danger" title={signInError} testID="login-signin-error" />
                : <AppText muted>{t('Loading...')}</AppText>}
          </Disclosure>
        </View>
      ) : null}

      <Section title={t('Usage')}>
        <View style={styles.inner}>
          <LoginUsageBars headline={headline} loading={usage.loading} failed={!!usage.error && !usage.data} testID="login-detail-usage" />
          {usage.error && !usage.data ? <Button label={t('Retry')} variant="ghost" icon="refresh" onPress={() => void usage.reload()} testID="login-detail-usage-retry" /> : null}
        </View>
      </Section>

      <Section title={t('Captains on this login')}>
        {captains.loading && !captains.data ? <ListRow title={t('Loading...')} /> : null}
        {captains.error && !captains.data ? (
          <ListRow title={t('Failed to load captains.')} subtitle={t('Retry')} icon="refresh" onPress={() => void captains.reload()} testID="login-captains-retry" />
        ) : null}
        {captains.data && bound.length === 0 ? (
          <ListRow title={canWrite ? t('No captains run as this login yet. Bind captains from a captain\'s Edit form (Login field).') : t('No captains run as this login yet.')} testID="login-captains-empty" />
        ) : null}
        {bound.map((c) => (
          <ListRow
            key={c.id}
            title={c.name}
            subtitle={[c.model || t('(runtime default)'), `${t('Running missions')}: ${c.activeMissionCount ?? 0} / ${c.maxConcurrency ?? 1}`].join(' · ')}
            accessory={<StatusBadge label={c.state} tone={statusTone(c.state)} />}
            accessibilityValue={c.state}
            onPress={() => router.push(`/captains/${encodeURIComponent(c.id)}` as Href)}
            testID={`login-captain-${c.id}`}
          />
        ))}
        {(captains.data?.totalRecords ?? 0) > bound.length ? (
          <ListRow title={t('Showing {{shown}} of {{total}}', { shown: bound.length, total: captains.data?.totalRecords ?? 0 })} />
        ) : null}
      </Section>

      <Section title={t('Login')}>
        <KeyValueRow label={t('ID')} value={login.id} mono onPress={() => void copyId()} testID="login-detail-id" />
        <KeyValueRow label={t('Name')} value={login.name} />
        <KeyValueRow label={t('Harness')} value={runtimeLabel(login.runtime)} />
        <KeyValueRow label={t('Host')} value={host} />
        <KeyValueRow label={t('Platform')} value={t(HOST_PLATFORM_LABELS[login.hostPlatform] ?? login.hostPlatform)} />
        <KeyValueRow label={t('Mode')} value={`${t(LOGIN_MODE_TEXT[login.mode] ?? login.mode)}: ${t(LOGIN_MODE_HINT[login.mode] ?? '')}`} />
        {login.mode === 'ApiKey' ? (
          <KeyValueRow label={t('API key')} value={login.hasApiKey ? t('ends {{preview}}', { preview: login.apiKeyPreview ?? '????' }) : t('No key stored yet.')} testID="login-detail-key" />
        ) : (
          <KeyValueRow label={t('Directory on the host')} value={login.configDirectory || t('The CLI\'s default location')} mono={!!login.configDirectory} />
        )}
        <KeyValueRow label={t('Organization')} value={login.accountOrganization} />
        <KeyValueRow label={t('Expires')} value={when(login.loginExpiresUtc, t('Not reported'))} />
        <KeyValueRow label={t('Last verified')} value={when(login.lastVerifiedUtc, t('Never'))} />
        <KeyValueRow label={t('Last renewal')} value={login.lastRenewalAttemptUtc
          ? [t(RENEWAL_TEXT[login.lastRenewalOutcome ?? ''] ?? login.lastRenewalOutcome ?? ''), formatRelativeTime(login.lastRenewalAttemptUtc),
            (login.renewalFailureStreak ?? 0) > 0 ? t('{{count}} failure(s) in a row', { count: login.renewalFailureStreak ?? 0 }) : null].filter(Boolean).join(' · ')
          : t('Never attempted')} />
        <KeyValueRow label={t('Maximum concurrent missions')} value={login.maxConcurrentMissions ?? t('Unlimited')} />
        <KeyValueRow label={t('Notes')} value={login.notes} />
        <KeyValueRow label={t('Created')} value={when(login.createdUtc, '-')} />
      </Section>

      <JsonSheet open={json} title={t('Login: {{name}}', { name: login.name })} data={login} onClose={() => setJson(false)} />
      {/* Draining stops every captain on the login from taking work, so it names them before it happens. */}
      <ConfirmDialog
        open={confirmDrain}
        title={t('Drain {{name}}', { name: identity })}
        message={[
          t('No new missions start on this login. Missions already running finish first. Activate it again at any time.'),
          bound.length > 0
            ? `${t('These captains stop taking new missions ({{count}}):', { count: captains.data?.totalRecords ?? bound.length })} ${bound.map((c) => c.name).join(', ')}`
            : t('No captains run as this login, so no captain is affected.'),
        ].join('\n\n')}
        confirmLabel={t('Drain login')}
        cancelLabel={t('Cancel')}
        onConfirm={() => { setConfirmDrain(false); void toggleActive(); }}
        onCancel={() => setConfirmDrain(false)}
        danger
        testID="login-drain-confirm"
      />
      <ApiKeySheet
        open={keyOpen}
        login={login}
        onClose={() => setKeyOpen(false)}
        onSaved={(result) => {
          setKeyOpen(false);
          query.setData((d) => (d ? { ...d, login: { ...d.login, hasApiKey: result.hasApiKey, apiKeyPreview: result.apiKeyPreview ?? null, apiKeyUpdatedUtc: result.apiKeyUpdatedUtc ?? null } } : d));
        }}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
  pad: { paddingHorizontal: spacing.lg, marginBottom: spacing.md },
  inner: { padding: spacing.lg },
  head: { paddingHorizontal: spacing.lg, paddingTop: spacing.md, paddingBottom: spacing.md, gap: spacing.xs },
  badges: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, marginTop: spacing.xs },
});
