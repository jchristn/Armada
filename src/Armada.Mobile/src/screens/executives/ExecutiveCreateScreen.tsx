import { Stack, useRouter, type Href } from 'expo-router';
import { useMemo, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { createExecutive, listCaptains, listExecutiveTemplates, listUsers, previewExecutive } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AuthorityKind, Captain, ExecutiveStartingPoint, StandingOrderDefinition, UserMaster } from 'armada-ai-client/types/models';
import { choiceProblem, executiveBody, executiveErrorText, executiveForm, executiveReadyText, formProblem, needsPlace, PERMISSION_TEXT, PERMISSIONS, permissionsOf, STARTING_POINTS, startingPointOf, type ExecutiveForm, type FormProblem, type ShipBy } from '@dashboard/lib/executives';
import { scheduleText, standingOrderBody, templateOrderForm } from '@dashboard/lib/standingOrders';
import { useAuth } from '../../auth/AuthContext';
import { AuthorityPreviewPanel } from '../../components/executives/AuthorityPreviewPanel';
import { DetailBody, FieldCard } from '../../components/resource/DetailParts';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { Disclosure } from '../../components/ui/Disclosure';
import { SelectField } from '../../components/ui/SelectSheet';
import { SwitchRow } from '../../components/ui/SwitchRow';
import { TextField } from '../../components/ui/TextField';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useFleets, useReference, useVessels } from '../../resource/lookups';
import { useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';

function Choices({ title, items, selected, onChange, empty, testID }: { title: string; items: { id: string; name: string; note?: string }[]; selected: string[]; onChange: (ids: string[]) => void; empty: string; testID: string }) {
  return (
    <Disclosure title={`${title} (${selected.length})`} initiallyOpen testID={testID}>
      {items.length === 0 ? <AppText muted>{empty}</AppText> : items.map((item) => (
        <SwitchRow key={item.id} label={item.name} hint={item.note} value={selected.includes(item.id)} onChange={(on) => onChange(on ? [...selected, item.id] : selected.filter((id) => id !== item.id))} testID={`${testID}-${item.id}`} />
      ))}
    </Disclosure>
  );
}

/** Create an executive: who it is, what it may do without asking, where, and with whom, with a preview of what that means. */
export function ExecutiveCreateScreen() {
  const { t } = useLocale();
  const router = useRouter();
  const { pushToast } = useNotifications();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const [form, setForm] = useState<ExecutiveForm>(executiveForm);
  const [problem, setProblem] = useState<FormProblem | null>(null);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const templates = useReference(async () => ({ objects: (await listExecutiveTemplates()).templates }));
  const fleets = useFleets();
  const vessels = useVessels();
  const captains = useReference<Captain>(() => listAll(listCaptains));
  const users = useReference<UserMaster>(async () => (isAdmin || isTenantAdmin ? listAll(listUsers) : { objects: [] }));

  const missing = choiceProblem(form);
  // Typing a name does not change what it may do, so it asks for no new preview.
  const previewKey = useMemo(() => JSON.stringify(executiveBody({ ...form, name: '', title: '', description: '', ownerUserId: '', order: null })), [form]);
  const preview = useLoad(() => previewExecutive(JSON.parse(previewKey) as ReturnType<typeof executiveBody>), [previewKey], { enabled: !missing, fallbackError: t('The preview could not be loaded.') });

  const point = startingPointOf(form.permissions);
  const shipBy: ShipBy = form.permissions.includes('Land') ? 'Land' : 'OpenPullRequest';
  const chosen = templates.find((row) => row.id === form.template);
  const set = (change: Partial<ExecutiveForm>) => { setForm((current) => ({ ...current, ...change })); setProblem(null); };
  const toggle = (kind: AuthorityKind, on: boolean) => set({ permissions: on ? [...form.permissions, kind] : form.permissions.filter((other) => other !== kind) });
  const problemOf = (field: FormProblem['field']) => (problem?.field === field ? t(problem.message) : null);
  const problemLine = (field: FormProblem['field']) => (problemOf(field) ? <AppText color="danger" accessibilityRole="alert">{problemOf(field)}</AppText> : null);

  async function create() {
    const wrong = formProblem(form);
    setProblem(wrong);
    if (wrong) { setError(t(wrong.message)); return; }
    setSaving(true);
    setError('');
    try {
      const made = await createExecutive(executiveBody(form));
      pushToast('success', executiveReadyText(form, made.name, t));
      router.replace(`/executives/${encodeURIComponent(made.id)}` as Href);
    } catch (err: unknown) {
      setError(executiveErrorText(err, t));
      setSaving(false);
    }
  }

  return (
    <DetailBody testID="executive-create">
      <Stack.Screen options={{ title: t('New executive') }} />
      <AppText muted>{t('An executive is an agent you talk to. It plans, gives work to captains and reports back to you. You decide what it may do without asking.')}</AppText>
      <FieldCard title={t('Who is it?')}><View style={styles.section}>
        <SelectField
          label={t('Start from')}
          value={form.template}
          onChange={(template) => { const brought = templates.find((row) => row.id === template)?.standingOrder; set({ template, order: brought ? templateOrderForm(brought, t) : null }); }}
          closeLabel={t('Close')}
          options={[{ value: '', label: t('Blank'), description: t('General instructions. You describe the job.') }, ...templates.map((row) => ({ value: row.id, label: t(row.title), description: t(row.description) }))]}
          testID="executive-template"
        />
        <TextField label={t('Name')} value={form.name} onChangeText={(name) => set({ name })} error={problemOf('name')} testID="executive-name" />
        <Disclosure title={t('Title, description and owner')}>
          <TextField label={t('Job title')} value={form.title} placeholder={chosen ? t(chosen.title) : undefined} onChangeText={(title) => set({ title })} />
          <TextField label={t('Description')} value={form.description} placeholder={chosen ? t(chosen.description) : undefined} onChangeText={(description) => set({ description })} multiline />
          {users.length > 0 ? (
            <SelectField
              label={t('Who does it answer to?')}
              value={form.ownerUserId}
              onChange={(ownerUserId) => set({ ownerUserId })}
              closeLabel={t('Close')}
              hint={t('This person gets its questions and approves what it asks for.')}
              options={[{ value: '', label: t('You') }, ...users.filter((row) => row.active && row.id !== user?.user?.id && row.tenantId === user?.user?.tenantId).map((row) => ({ value: row.id, label: row.email }))]}
            />
          ) : null}
        </Disclosure>
      </View></FieldCard>
      <FieldCard title={t('What may it do without asking?')}><View style={styles.section}>
        <SelectField<ExecutiveStartingPoint | ''>
          label={t('Pick a starting point. You can change it later.')}
          value={point ?? ''}
          placeholder={t('You chose your own mix of permissions below.')}
          onChange={(key) => { if (key) set({ permissions: permissionsOf(key, shipBy) }); }}
          closeLabel={t('Close')}
          options={STARTING_POINTS.map((row) => ({ value: row.key, label: t(row.name), description: t(row.detail) }))}
          testID="executive-point"
        />
        {point === 'Ship' ? (
          <SelectField<ShipBy>
            label={t('How does finished work get out?')}
            value={shipBy}
            onChange={(next) => set({ permissions: permissionsOf('Ship', next) })}
            closeLabel={t('Close')}
            options={[{ value: 'OpenPullRequest', label: t('It opens a pull request, and a person merges it') }, { value: 'Land', label: t('It merges into the main branch itself') }]}
          />
        ) : null}
        {form.permissions.includes('Hire') ? <TextField label={t('How many employees may it have?')} value={form.headcount} onChangeText={(headcount) => set({ headcount })} keyboardType="number-pad" error={problemOf('headcount')} testID="executive-headcount" /> : null}
        <Disclosure title={t('Choose each permission yourself')} testID="executive-permissions">
          {PERMISSIONS.map((kind) => <SwitchRow key={kind} label={t(PERMISSION_TEXT[kind].name)} hint={t(PERMISSION_TEXT[kind].detail)} value={form.permissions.includes(kind)} onChange={(on) => toggle(kind, on)} testID={`executive-permission-${kind}`} />)}
        </Disclosure>
      </View></FieldCard>
      {needsPlace(form) ? (
        <FieldCard title={t('Where may it work?')}><View style={styles.section}>
          <SwitchRow label={t('Everywhere, repositories added later included')} value={form.anyPlace} onChange={(anyPlace) => set({ anyPlace })} testID="executive-any-place" />
          {!form.anyPlace ? (
            <>
              <Choices title={t('Vessels (repositories)')} items={vessels} selected={form.vesselIds} onChange={(vesselIds) => set({ vesselIds })} empty={t('No repositories yet.')} testID="executive-vessels" />
              <Choices title={t('Fleets (groups of repositories)')} items={fleets} selected={form.fleetIds} onChange={(fleetIds) => set({ fleetIds })} empty={t('No fleets yet.')} testID="executive-fleets" />
            </>
          ) : null}
          {problemLine('place')}
        </View></FieldCard>
      ) : null}
      <FieldCard title={t('Which captains may it use?')}><View style={styles.section}>
        <AppText muted>{t('Captains are the coding agents that run on your computers. The executive runs on them and gives them work.')}</AppText>
        <SwitchRow label={t('Any captain')} value={form.anyCaptain} onChange={(anyCaptain) => set({ anyCaptain })} testID="executive-any-captain" />
        {!form.anyCaptain ? <Choices title={t('Captains')} items={captains.map((captain) => ({ id: captain.id, name: captain.name, note: captain.runtime }))} selected={form.captainIds} onChange={(captainIds) => set({ captainIds })} empty={t('No captains yet.')} testID="executive-captains" /> : null}
        {problemLine('captains')}
      </View></FieldCard>
      <FieldCard title={t('What does it look after by itself?')} testID="executive-order"><View style={styles.section}>
        {!form.order ? <AppText muted>{t('Nothing yet. It works only when somebody talks to it. You can add a standing order after you create it.')}</AppText> : (
          <>
            <AppText muted>{t('This standing order comes with the template. Without one, it works only when somebody talks to it.')}</AppText>
            <AppText variant="subheading">{form.order.title}</AppText>
            <AppText variant="caption" muted>{scheduleText(t, standingOrderBody(form.order, null) as StandingOrderDefinition)}</AppText>
            <AppText>{form.order.objective}</AppText>
            <SwitchRow label={t('Start it as soon as the executive is created')} hint={form.order.start ? t('Each wake runs an agent and uses your allowance. You can pause it at any time.') : t('It is kept as a draft and wakes nobody until you start it.')} value={form.order.start} onChange={(start) => set({ order: form.order && { ...form.order, start } })} testID="executive-order-start" />
          </>
        )}
      </View></FieldCard>
      <FieldCard title={t('What this means')}><View style={styles.section}>
        {missing ? <AppText muted>{t(missing.message)}</AppText>
          : preview.error ? <AppText color="danger" accessibilityRole="alert">{preview.error}</AppText>
            : preview.data ? <AuthorityPreviewPanel preview={preview.data} captains={preview.data.captains} /> : <AppText muted>{t('Loading...')}</AppText>}
      </View></FieldCard>
      <View style={styles.actions}>
        {error ? <AppText color="danger" accessibilityRole="alert">{error}</AppText> : null}
        {form.permissions.length > 0 ? <AppText variant="caption" muted>{t('You confirm this with your face, your fingerprint or your password, because it may act without asking.')}</AppText> : null}
        <Button label={t('Create executive')} onPress={() => void create()} busy={saving} testID="executive-create-submit" />
      </View>
    </DetailBody>
  );
}

const styles = StyleSheet.create({ section: { padding: spacing.lg, gap: spacing.sm }, actions: { gap: spacing.sm, marginTop: spacing.md } });
