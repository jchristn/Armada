import { getCalendars } from 'expo-localization';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { getDeliveryPreferences, setDeliveryPreferences } from 'armada-ai-client';
import type { DeliveryMode, DeliveryPreferences, InboxTier, QuietHours } from 'armada-ai-client/types/models';
import { DELIVERY_MODE_TEXT, NEEDS_YOU_KIND_TEXT, TIER_TEXT } from '@dashboard/lib/executiveRecords';
import { AppText, Button, Section } from '../components/ui';
import { SelectField } from '../components/ui/SelectSheet';
import { SwitchRow } from '../components/ui/SwitchRow';
import { TextField } from '../components/ui/TextField';
import { useLocale } from '../i18n/LocaleContext';
import { errorText, useLoad } from '../resource/useLoad';
import { spacing } from '../theme/typography';

const TIERS: readonly InboxTier[] = ['Decision', 'Problem', 'Notice'];
const MODES = Object.keys(DELIVERY_MODE_TEXT) as DeliveryMode[];

/** The value of an exception that is taken away again. */
const FOLLOW = 'follow';

/** Pure: whether a text is a time of the day as the server reads it (HH:mm). */
export function isTimeOfDay(text: string): boolean {
  return /^([01]\d|2[0-3]):[0-5]\d$/.test(text.trim());
}

/** The time zone of this phone, or UTC when it does not say. */
export function phoneTimeZone(): string {
  try { return getCalendars()[0]?.timeZone || 'UTC'; } catch { return 'UTC'; }
}

/** The hours in which nothing is sent, with the fields to change them. */
function QuietHoursFields({ quiet, busy, onSave }: { quiet: QuietHours; busy: boolean; onSave: (next: QuietHours) => void }) {
  const { t } = useLocale();
  const [draft, setDraft] = useState(quiet);
  const [checked, setChecked] = useState(false);
  const here = phoneTimeZone();
  const timeError = (value: string) => (checked && !isTimeOfDay(value) ? t('Write the time as 22:30.') : null);
  const changed = draft.start !== quiet.start || draft.end !== quiet.end || draft.timeZone !== quiet.timeZone;

  function save() {
    setChecked(true);
    if (isTimeOfDay(draft.start) && isTimeOfDay(draft.end) && draft.timeZone.trim()) onSave({ ...draft, start: draft.start.trim(), end: draft.end.trim(), timeZone: draft.timeZone.trim() });
  }

  return (
    <View testID="quiet-hours-fields">
      <View style={styles.times}>
        <View style={styles.time}><TextField label={t('From')} value={draft.start} onChangeText={(start) => setDraft({ ...draft, start })} error={timeError(draft.start)} placeholder="22:00" keyboardType="numbers-and-punctuation" maxLength={5} testID="quiet-start" /></View>
        <View style={styles.time}><TextField label={t('Until')} value={draft.end} onChangeText={(end) => setDraft({ ...draft, end })} error={timeError(draft.end)} placeholder="07:00" keyboardType="numbers-and-punctuation" maxLength={5} testID="quiet-end" /></View>
      </View>
      <TextField label={t('Time zone')} value={draft.timeZone} onChangeText={(timeZone) => setDraft({ ...draft, timeZone })} error={checked && !draft.timeZone.trim() ? t('Enter a time zone, such as Europe/Paris.') : null} autoCapitalize="none" autoCorrect={false} testID="quiet-zone" />
      {draft.timeZone !== here ? <Button label={t('Use the time zone of this phone ({{zone}})', { zone: here })} variant="ghost" onPress={() => setDraft({ ...draft, timeZone: here })} testID="quiet-zone-here" /> : null}
      {changed ? <Button label={t('Save quiet hours')} variant="secondary" busy={busy} onPress={save} testID="quiet-save" /> : null}
      <SwitchRow
        label={t('Let requests through')}
        hint={t('Requests that wait for your answer still reach you in quiet hours.')}
        value={quiet.firstTierBreaks}
        disabled={busy}
        onChange={(firstTierBreaks) => onSave({ ...quiet, firstTierBreaks })}
        testID="quiet-break"
      />
    </View>
  );
}

/**
 * What reaches the person, on every device: how each group of Needs You items is delivered, exceptions for single kinds, and
 * quiet hours. It stands above the switches of this phone (NotificationSettingsSection) and says how the two differ.
 */
export function DeliveryPreferencesSection() {
  const { t } = useLocale();
  const { data, loading, error, reload, setData } = useLoad(() => getDeliveryPreferences(), [], { fallbackError: t('Your delivery preferences could not be read.') });
  const [busy, setBusy] = useState(false);
  const [saveError, setSaveError] = useState('');

  const modes = MODES.map((mode) => ({ value: mode, label: t(DELIVERY_MODE_TEXT[mode].label), description: t(DELIVERY_MODE_TEXT[mode].hint) }));

  async function save(next: DeliveryPreferences) {
    setBusy(true);
    setSaveError('');
    try {
      setData(await setDeliveryPreferences(next));
    } catch (err: unknown) {
      setSaveError(errorText(err, t('The change could not be saved.')));
    } finally {
      setBusy(false);
    }
  }

  function setKind(kind: string, mode: DeliveryMode | typeof FOLLOW) {
    if (!data) return;
    const others = data.kinds.filter((row) => row.kind !== kind);
    void save({ ...data, kinds: mode === FOLLOW ? others : [...others, { kind, mode }] });
  }

  const free = Object.keys(NEEDS_YOU_KIND_TEXT).filter((kind) => !data?.kinds.some((row) => row.kind === kind));

  return (
    <Section title={t('What is sent to you')} footer={t('This applies to you on every phone and tablet. Below, you choose what this phone shows of it.')}>
      <View style={styles.pad} testID="delivery-preferences">
        {loading && !data ? <AppText muted>{t('Loading...')}</AppText> : null}
        {error && !data ? (
          <>
            <AppText color="danger" accessibilityRole="alert">{error}</AppText>
            <Button label={t('Retry')} variant="secondary" onPress={() => void reload()} />
          </>
        ) : null}
        {saveError ? <AppText color="danger" accessibilityRole="alert" accessibilityLiveRegion="polite" testID="delivery-error">{saveError}</AppText> : null}
        {data ? (
          <>
            {TIERS.map((tier) => (
              <SelectField<DeliveryMode>
                key={tier}
                label={t(TIER_TEXT[tier].label)}
                hint={t(TIER_TEXT[tier].hint)}
                value={data.tiers.find((row) => row.tier === tier)?.mode ?? 'PushNow'}
                options={modes}
                disabled={busy}
                closeLabel={t('Close')}
                onChange={(mode) => void save({ ...data, tiers: [...data.tiers.filter((row) => row.tier !== tier), { tier, mode }] })}
                testID={`delivery-tier-${tier}`}
              />
            ))}
            {data.kinds.map(({ kind, mode }) => (
              <SelectField<DeliveryMode | typeof FOLLOW>
                key={kind}
                label={t('Exception: {{kind}}', { kind: t(NEEDS_YOU_KIND_TEXT[kind] ?? kind) })}
                value={mode}
                options={[...modes, { value: FOLLOW, label: t('No exception'), description: t('Treat it like the rest of its group.') }]}
                disabled={busy}
                closeLabel={t('Close')}
                onChange={(next) => setKind(kind, next)}
                testID={`delivery-kind-${kind}`}
              />
            ))}
            {free.length > 0 ? (
              <SelectField
                label={t('Make an exception')}
                value=""
                placeholder={t('Choose...')}
                options={free.map((kind) => ({ value: kind, label: t(NEEDS_YOU_KIND_TEXT[kind]) }))}
                disabled={busy}
                closeLabel={t('Close')}
                onChange={(kind) => setKind(kind, 'PushNow')}
                testID="delivery-kind-add"
              />
            ) : null}
            <SwitchRow
              label={t('Quiet hours')}
              hint={t('Nothing is sent in these hours. What came in waits in Needs You.')}
              value={!!data.quietHours}
              disabled={busy}
              onChange={(on) => void save({ ...data, quietHours: on ? { timeZone: phoneTimeZone(), start: '22:00', end: '07:00', firstTierBreaks: true } : null })}
              testID="quiet-hours"
            />
            {data.quietHours ? <QuietHoursFields key={`${data.quietHours.start}|${data.quietHours.end}|${data.quietHours.timeZone}`} quiet={data.quietHours} busy={busy} onSave={(quietHours) => void save({ ...data, quietHours })} /> : null}
          </>
        ) : null}
      </View>
    </Section>
  );
}

const styles = StyleSheet.create({
  pad: { padding: spacing.md },
  times: { flexDirection: 'row', gap: spacing.md },
  time: { flex: 1 },
});
