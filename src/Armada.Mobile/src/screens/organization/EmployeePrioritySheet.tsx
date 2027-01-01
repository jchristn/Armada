import { useEffect, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { CAPTAIN_TIERS } from '@dashboard/lib/captainForm';
import { useEmployeePriorityPreview } from '@dashboard/lib/useEmployeePriorityPreview';
import { EMPLOYEE_STRATEGIES, employeeRoutingForm, employeeStrategyPayload, validateEmployeePriorities, employeePriorityTargets, priorityTarget, priorityTargetPatch, type EmployeeRoutingForm } from '@dashboard/lib/employeePriorities';
import { STRATEGY_TEXT } from '@dashboard/lib/captainTarget';
import { loginIdentity, runtimeLabel } from '@dashboard/lib/runtimeLogins';
import { useRuntimeLoginOptions } from '@dashboard/lib/useRuntimeLoginOptions';
import { enumerateModelEndpoints, listCaptains } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Captain, ModelEndpoint, Employee, EmployeeCaptainPriority } from 'armada-ai-client/types/models';
import { BottomSheet } from '../../components/ui/BottomSheet';
import { FormActions } from '../../components/ui/StickyFooter';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { SelectField } from '../../components/ui/SelectSheet';
import { TextField } from '../../components/ui/TextField';
import { useLocale } from '../../i18n/LocaleContext';
import { errorText } from '../../resource/useLoad';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';

interface Props {
  employee: Partial<Employee>;
  onClose: () => void;
  onSave: (routing: EmployeeRoutingForm) => Promise<void>;
  /** Which list the sheet edits: the captain priorities (default) or the tier-up ladder (RS-5.6). */
  list?: 'captainPriorities' | 'ladder';
  /** Whose list this is: an employee's (default), or the server's captains for conversations, which has no availability or strategy. */
  scope?: 'employee' | 'server';
}

/**
 * Structured ordered matcher editor; state is discarded when the sheet is closed. Each entry matches on runtime, model,
 * endpoint and minimum tier, and (1.6.0) one captain and one runtime login, all ANDed, with how many active captains
 * match it today. The captain priorities also carry the employee's selection strategy (Server setting by default).
 */
export function EmployeePrioritySheet({ employee, onClose, onSave, list = 'captainPriorities', scope = 'employee' }: Props) {
  const { t } = useLocale();
  const ladder = list === 'ladder';
  const server = scope === 'server';
  const itemLabel = (number: number) => ladder ? t('Rung {{number}}', { number }) : t('Priority {{number}}', { number });
  const { colors } = useTheme();
  const [routing, setRouting] = useState(() => employeeRoutingForm(employee));
  const [error, setError] = useState('');
  const [endpoints, setEndpoints] = useState<ModelEndpoint[]>([]);
  useEffect(() => {
    let active = true;
    Promise.resolve().then(() => listAll(enumerateModelEndpoints)).then(page => { if (active) setEndpoints(page?.objects ?? []); })
      .catch(err => { if (active) setError(errorText(err, t('Failed to load endpoints.'))); });
    return () => { active = false; };
  }, [t]);
  // Captains and logins feed the Captain and Login matchers; "matches now" comes from the router preview (1.6.0).
  const [captains, setCaptains] = useState<Captain[] | null>(null);
  useEffect(() => {
    let active = true;
    Promise.resolve().then(() => listAll(listCaptains)).then(page => { if (active) setCaptains(page?.objects ?? []); }).catch(() => { if (active) setCaptains(null); });
    return () => { active = false; };
  }, []);
  const loginOptions = useRuntimeLoginOptions();
  const preview = useEmployeePriorityPreview(employee?.name, routing[list], routing.priorityAvailability, routing.priorityExhaustion);
  const targets = employeePriorityTargets(endpoints);
  function choices(priority: EmployeeCaptainPriority) {
    const selected = priorityTarget(priority);
    return selected && !targets.some(option => option.value === selected)
      ? [...targets, { value: selected, label: priority.runtime === 'ApiEndpoint' ? `API Endpoint: ${priority.endpoint ?? t('Any')}` : selected }]
      : targets;
  }
  const [saving, setSaving] = useState(false);
  function update(index: number, patch: Partial<EmployeeCaptainPriority>) {
    setRouting(r => ({ ...r, [list]: r[list].map((p, i) => i === index ? { ...p, ...patch } : p) }));
  }
  function move(index: number, offset: number) {
    setRouting(r => {
      const priorities = [...r[list]];
      [priorities[index], priorities[index + offset]] = [priorities[index + offset], priorities[index]];
      return { ...r, [list]: priorities };
    });
  }
  async function save() {
    const validation = validateEmployeePriorities(routing[list]);
    if (validation) { setError(t(validation)); return; }
    setSaving(true);
    try { await onSave(routing); onClose(); }
    catch (err) { setError(errorText(err, t('Save failed.'))); }
    finally { setSaving(false); }
  }
  const any = [{ value: '', label: t('Any') }];
  return <BottomSheet open title={t(ladder ? 'Tier-up ladder' : server ? 'Captains for conversations and disputes' : 'Captain priorities')} onClose={saving ? () => {} : onClose} closeLabel={t('Close')} testID={ladder ? 'employee-tier-up-ladder-sheet' : 'employee-priorities'}
    footer={<FormActions><Button label={t('Cancel')} variant="ghost" onPress={onClose} disabled={saving} style={styles.button} /><Button label={t('Save')} onPress={() => { void save(); }} busy={saving} style={styles.button} /></FormActions>}>
    <AppText muted style={styles.intro}>{t(ladder ? 'Rungs run from the weakest captain at the top to the strongest at the bottom. An empty ladder tiers up only to a higher tier.' : server ? 'Priorities run from top to bottom. An empty list lets any captain that can answer do it.' : 'Priorities run from top to bottom. Empty lists use the default captain routing.')}</AppText>
    {routing[list].map((priority, index) => <View key={index} style={[styles.card, { borderColor: colors.border, backgroundColor: colors.background }]}>
      <AppText variant="subheading" muted accessibilityRole="header" style={styles.cardTitle}>{itemLabel(index + 1)}</AppText>
      <SelectField label={t('Runtime')} value={priorityTarget(priority)} closeLabel={t('Close')} options={[...any, ...choices(priority)]} onChange={target => update(index, priorityTargetPatch(target, priority))} />
      <TextField label={t('Model')} value={priority.model ?? ''} onChangeText={model => update(index, { model: model || null })} autoCapitalize="none" />
      {priority.runtime === 'ApiEndpoint'
        ? <SelectField label={t('Endpoint')} value={priority.endpoint ?? ''} closeLabel={t('Close')}
          options={[...any, ...choices(priority).filter(option => option.value.startsWith('endpoint:')).map(option => ({ ...option, value: option.value.slice('endpoint:'.length) }))]}
          onChange={endpoint => update(index, { endpoint: endpoint || null })} />
        : <TextField label={t('Endpoint')} value={priority.endpoint ?? ''} editable={priority.runtime === 'Mux'} onChangeText={endpoint => update(index, { endpoint: endpoint || null })} autoCapitalize="none" />}
      <SelectField label={t('Minimum tier')} value={priority.minimumTier ?? ''} closeLabel={t('Close')} options={[...any, ...CAPTAIN_TIERS.map(tier => ({ value: tier, label: t(tier) }))]} onChange={minimumTier => update(index, { minimumTier: minimumTier || null })} />
      <SelectField label={t('Captain')} value={priority.captainId ?? ''} closeLabel={t('Close')}
        hint={t('Match only this one captain (1.6.0). Combined with the other fields, which must also match. Any matches every captain.')}
        options={[...any, ...(captains ?? []).filter(c => !priority.runtime || c.runtime === priority.runtime || c.id === priority.captainId).map(c => ({ value: c.id, label: `${c.name} (${runtimeLabel(c.runtime)})` })),
          ...(priority.captainId && !(captains ?? []).some(c => c.id === priority.captainId) ? [{ value: priority.captainId, label: priority.captainId }] : [])]}
        onChange={captainId => update(index, { captainId: captainId || null })} testID={`priority-captain-${index}`} />
      <SelectField label={t('Login')} value={priority.loginId ?? ''} closeLabel={t('Close')}
        hint={t('Match only captains bound to this runtime login (1.6.0), so this priority uses that account. Any matches every login, including the host default.')}
        options={[...any, ...loginOptions.logins.filter(l => !priority.runtime || l.runtime === priority.runtime || l.id === priority.loginId).map(l => ({ value: l.id, label: `${loginIdentity(l)} (${runtimeLabel(l.runtime)})` })),
          ...(priority.loginId && !loginOptions.logins.some(l => l.id === priority.loginId) ? [{ value: priority.loginId, label: priority.loginId }] : [])]}
        onChange={loginId => update(index, { loginId: loginId || null })} testID={`priority-login-${index}`} />
      {(() => {
        // The router's own count for this row (unsaved edits included), never a guess from the captain list.
        const row = preview.preview?.priorities?.find((p) => p.index === index);
        if (!row) return null;
        const none = row.matchCount === 0;
        return <AppText variant="caption" color={none ? 'warning' : undefined} muted={!none} accessibilityRole={none ? 'alert' : undefined} style={styles.matches} testID={`priority-matches-${index}`}>
          {none ? t('Matches no captain today') : t('{matched, plural, one {Matches now: # captain} other {Matches now: # captains}}, {{eligible}} can take work, {{free}} free', { matched: row.matchCount, eligible: row.eligibleCount, free: row.freeCount })}
        </AppText>;
      })()}
      <View style={styles.actions}>
        <Button label={t('Move up')} icon="arrow-up" onPress={() => move(index, -1)} disabled={index === 0} variant="secondary" style={styles.button} />
        <Button label={t('Move down')} icon="arrow-down" onPress={() => move(index, 1)} disabled={index === routing[list].length - 1} variant="secondary" style={styles.button} />
        <Button label={t(ladder ? 'Remove rung' : 'Remove priority')} icon="trash-outline" onPress={() => setRouting(r => ({ ...r, [list]: r[list].filter((_, i) => i !== index) }))} variant="danger" style={styles.button} />
      </View>
    </View>)}
    {/* Choosing a runtime adds the priority at once: a separate pick-then-press step let a choice that was never added
        be saved as an empty list. */}
    <SelectField label={t(ladder ? 'Add rung' : 'Add priority')} value="" placeholder={t('Choose a runtime to add')} closeLabel={t('Close')} options={targets}
      onChange={(target) => { if (target) setRouting(r => ({ ...r, [list]: [...r[list], priorityTargetPatch(target)] })); }} />
    {ladder ? null : <>{server ? null : <SelectField label={t('When a priority is unavailable')} closeLabel={t('Close')} value={routing.priorityAvailability} options={[{ value: 'FallThrough', label: t('Try lower priorities') }, { value: 'WaitForFirstPriority', label: t('Wait for the first priority') }]} onChange={priorityAvailability => setRouting(r => ({ ...r, priorityAvailability }))} />}
    <SelectField label={t('When all priorities are unavailable')} closeLabel={t('Close')} value={routing.priorityExhaustion} disabled={routing.priorityAvailability === 'WaitForFirstPriority'} hint={server ? t('Wait keeps the turn waiting and never uses another captain. Use any eligible captain tries the others after the listed ones.') : undefined} options={[{ value: 'Wait', label: t('Wait') }, { value: 'UseEligibleCaptain', label: t('Use any eligible captain') }]} onChange={priorityExhaustion => setRouting(r => ({ ...r, priorityExhaustion }))} />
    {server ? null : <SelectField label={t('Selection strategy')} closeLabel={t('Close')} value={routing.selectionStrategy ?? ''}
      hint={t('How this employee picks among captains that match: First available takes the first free one, Lowest usage takes the captain whose login has the most allowance left, Drain one login first uses up one login before the next. Server setting uses Settings > Server > Captain selection.')}
      options={[{ value: '', label: t('Server setting') }, ...EMPLOYEE_STRATEGIES.map(strategy => ({ value: strategy, label: t(STRATEGY_TEXT[strategy]) }))]}
      onChange={value => setRouting(r => ({ ...r, selectionStrategy: employeeStrategyPayload(value) }))} testID="employee-strategy" />}</>}
    {error ? <AppText accessibilityRole="alert" color="danger">{error}</AppText> : null}
  </BottomSheet>;
}

const styles = StyleSheet.create({
  intro: { marginBottom: spacing.lg },
  card: { borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, padding: spacing.md, marginBottom: spacing.lg },
  cardTitle: { textTransform: 'uppercase', marginBottom: spacing.sm },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  matches: { marginBottom: spacing.md },
  button: { marginBottom: 0 },
});
