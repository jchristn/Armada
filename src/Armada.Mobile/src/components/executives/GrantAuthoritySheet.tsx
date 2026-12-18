import { useMemo, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { grantAuthority, previewAuthority } from 'armada-ai-client';
import type { AuthorityGrantRequest, AuthorityKind, AuthorityScope } from 'armada-ai-client/types/models';
import { DEFAULT_HEADCOUNT, grantOf, PERMISSION_TEXT, PERMISSIONS, PLACE_KINDS } from '@dashboard/lib/executives';
import { containmentText } from '@dashboard/lib/serverWords';
import { useLocale } from '../../i18n/LocaleContext';
import { useFleets, useVessels } from '../../resource/lookups';
import { errorText, useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Banner } from '../ui/Banner';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';
import { Disclosure } from '../ui/Disclosure';
import { SelectField } from '../ui/SelectSheet';
import { SwitchRow } from '../ui/SwitchRow';
import { TextField } from '../ui/TextField';

const DAY_MS = 86400000;

type Ends = 'never' | '1' | '7' | '30';

/** Let an employee do one kind of act without asking: what, where, until when, and what stays unprotected. Mounted only while open. */
export function GrantAuthoritySheet({ employee, kind: initialKind = 'Dispatch', reason = '', onClose, onGranted }: {
  employee: { id: string; name: string };
  kind?: AuthorityKind;
  /** Why the form is open, in the reader's language; it is kept with the permission. */
  reason?: string;
  onClose: () => void;
  onGranted: () => void;
}) {
  const { t } = useLocale();
  const vessels = useVessels();
  const fleets = useFleets();
  const [kind, setKind] = useState<AuthorityKind>(initialKind);
  const [anywhere, setAnywhere] = useState(true);
  const [fleetIds, setFleetIds] = useState<string[]>([]);
  const [vesselIds, setVesselIds] = useState<string[]>([]);
  const [headcount, setHeadcount] = useState(String(DEFAULT_HEADCOUNT));
  const [ends, setEnds] = useState<Ends>('never');
  const [delegable, setDelegable] = useState(false);
  const [note, setNote] = useState(reason);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const placed = PLACE_KINDS.includes(kind);

  const problem = placed && !anywhere && fleetIds.length + vesselIds.length === 0 ? t('Choose where it may work: a fleet, a vessel, or all of them.')
    : kind === 'Hire' && !(/^\d+$/.test(headcount.trim()) && Number(headcount) >= 1) ? t('Enter how many employees it may have, as a number of 1 or more.') : '';
  const draft = useMemo<AuthorityGrantRequest>(() => {
    const places: AuthorityScope[] = anywhere ? [{ kind: 'Vessel', value: '*' }]
      : [...fleetIds.map((value) => ({ kind: 'Fleet', value })), ...vesselIds.map((value) => ({ kind: 'Vessel', value }))];
    return { ...grantOf(kind, Number(headcount)), ...(placed ? { scopes: places } : {}), delegable };
  }, [kind, placed, anywhere, fleetIds, vesselIds, headcount, delegable]);
  const draftKey = JSON.stringify(draft);
  const preview = useLoad(() => previewAuthority(employee.id, { drafts: [draft] }), [employee.id, draftKey], { enabled: !problem });
  const toggle = (ids: string[], id: string, on: boolean) => (on ? [...ids, id] : ids.filter((other) => other !== id));

  async function grant() {
    setBusy(true);
    setError('');
    try {
      await grantAuthority(employee.id, { ...draft, expiresUtc: ends === 'never' ? null : new Date(Date.now() + Number(ends) * DAY_MS).toISOString(), reason: note.trim() || null });
      onGranted();
    } catch (err: unknown) {
      setError(errorText(err, t('The permission was not given.')));
      setBusy(false);
    }
  }

  const containment = preview.data?.containment;
  return (
    <BottomSheet
      open
      title={t('Give {{name}} a permission', { name: employee.name })}
      onClose={() => { if (!busy) onClose(); }}
      closeLabel={t('Cancel')}
      testID="grant-sheet"
      footer={(
        <>
          <Button label={t('Give permission')} onPress={() => void grant()} disabled={!!problem} busy={busy} testID="grant-confirm" />
          <Button label={t('Cancel')} variant="ghost" onPress={onClose} disabled={busy} />
        </>
      )}
    >
      <View style={styles.body}>
        <AppText muted>{t('It does this without asking you from now on. You may be asked for your password, and you can take it back at any time.')}</AppText>
        {error ? <AppText color="danger" accessibilityRole="alert">{error}</AppText> : null}
        <SelectField<AuthorityKind>
          label={t('What it may do')}
          value={kind}
          onChange={setKind}
          closeLabel={t('Close')}
          hint={t(PERMISSION_TEXT[kind].detail)}
          options={PERMISSIONS.map((option) => ({ value: option, label: t(PERMISSION_TEXT[option].name), description: t(PERMISSION_TEXT[option].detail) }))}
          testID="grant-kind"
        />
        {placed ? (
          <>
            <SwitchRow label={t('Every vessel')} value={anywhere} onChange={setAnywhere} testID="grant-anywhere" />
            {!anywhere ? (
              <>
                <AppText variant="label">{t('Fleets')}</AppText>
                {fleets.length === 0 ? <AppText muted>{t('There are no fleets.')}</AppText> : fleets.map((row) => <SwitchRow key={row.id} label={row.name} value={fleetIds.includes(row.id)} onChange={(on) => setFleetIds(toggle(fleetIds, row.id, on))} />)}
                <AppText variant="label">{t('Vessels')}</AppText>
                {vessels.length === 0 ? <AppText muted>{t('There are no vessels.')}</AppText> : vessels.map((row) => <SwitchRow key={row.id} label={row.name} value={vesselIds.includes(row.id)} onChange={(on) => setVesselIds(toggle(vesselIds, row.id, on))} testID={`grant-vessel-${row.id}`} />)}
              </>
            ) : null}
          </>
        ) : null}
        {kind === 'Hire' ? <TextField label={t('Most employees below it')} value={headcount} onChangeText={setHeadcount} keyboardType="number-pad" /> : null}
        <Disclosure title={t('More choices')}>
          <SelectField<Ends>
            label={t('Until')}
            value={ends}
            onChange={setEnds}
            closeLabel={t('Close')}
            options={[{ value: 'never', label: t('Until you take it back') }, { value: '1', label: t('1 day') }, { value: '7', label: t('1 week') }, { value: '30', label: t('30 days') }]}
          />
          <SwitchRow label={t('It may pass this on to employees of its team')} value={delegable} onChange={setDelegable} />
          <TextField label={t('Reason (optional)')} value={note} maxLength={500} onChangeText={setNote} />
        </Disclosure>
        {problem ? <AppText muted accessibilityLiveRegion="polite">{problem}</AppText> : null}
        {containment ? <Banner tone="warning" title={t('What protects your computer')} message={containmentText(t, containment)} /> : null}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({ body: { gap: spacing.md } });
