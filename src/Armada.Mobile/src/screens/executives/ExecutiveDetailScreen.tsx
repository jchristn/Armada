import { Stack, useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { enumerateConversations, enumerateFreezes, enumerateLineages, enumerateOfficeMembers, getExecutive, getObjective, getOrganizationSubtree, removeOfficeMember, setOfficeMember } from 'armada-ai-client';
import type { Employee, Freeze, Objective, OfficeMember, OrganizationTreeNode } from 'armada-ai-client/types/models';
import { canRelease, FREEZE_SCOPE_TEXT, FREEZES_PATH } from '@dashboard/lib/freezes';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { useAuth } from '../../auth/AuthContext';
import { statusTone } from '../../components/ask/statusTone';
import { PlaceFreezeSheet, ReleaseFreezeSheet } from '../../components/freezes/FreezeSheets';
import { ActionBar, DetailBody, DetailHeader, DetailPending, FieldCard } from '../../components/resource/DetailParts';
import { ResourceRow, useConfirm } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { SegmentedControl } from '../../components/ui/SegmentedControl';
import { SelectField } from '../../components/ui/SelectSheet';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { SwitchRow } from '../../components/ui/SwitchRow';
import { useLocale } from '../../i18n/LocaleContext';
import { employeeStatusBadge } from '../../lib/duties';
import { employeePath } from '../../navigation/hubLinks';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { usePeople } from '../../resource/people';
import { errorText, useLoad, useReloadOnFocus } from '../../resource/useLoad';
import { usePagedLoad } from '../activity/usePagedLoad';

const OBJECTIVE_LIMIT = 10;
const TEAM_LIMIT = 15;

export type ExecutiveTab = 'desk' | 'members';

interface Desk {
  executive: Employee;
  freezes: Freeze[];
  objectives: Objective[];
  team: Employee[];
}

function everybody(node: OrganizationTreeNode): Employee[] {
  return [node.employee, ...node.reports.flatMap(everybody)];
}

/** The objectives that the conversations and the open work of an executive are about, newest first. */
async function readObjectives(executiveId: string): Promise<Objective[]> {
  const [conversations, lineages] = await Promise.all([
    enumerateConversations({ employeeId: executiveId, maxResults: 100 }),
    enumerateLineages({ rootEmployeeId: executiveId, rootKind: 'Objective', maxResults: 100 }),
  ]);
  const ids = [...new Set([...conversations.objects.map((row) => row.objectiveId), ...lineages.objects.map((row) => row.rootReference)].filter((id): id is string => !!id))];
  const read = await Promise.all(ids.slice(0, OBJECTIVE_LIMIT).map((id) => getObjective(id).catch(() => null)));
  return read.filter((objective): objective is Objective => !!objective);
}

async function readDesk(id: string): Promise<Desk> {
  const [executive, freezes, objectives, tree] = await Promise.all([
    getExecutive(id), enumerateFreezes({ status: 'Active', maxResults: 100 }), readObjectives(id), getOrganizationSubtree(id),
  ]);
  const team = everybody(tree);
  const ids = new Set(team.map((employee) => employee.id));
  return {
    executive,
    freezes: freezes.objects.filter((freeze) => freeze.scope === 'Tenant' || freeze.scope === 'Server' || (!!freeze.scopeId && ids.has(freeze.scopeId))),
    objectives,
    team: team.slice(1),
  };
}

/** Who may talk to an executive, and who may answer its requests. */
function Members({ executive, canChange }: { executive: Employee; canChange: boolean }) {
  const { t, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const people = usePeople();
  const { confirm, dialog } = useConfirm('member-confirm');
  const members = usePagedLoad((page) => enumerateOfficeMembers(executive.id, page), [executive.id], { fallbackError: t('The members could not be read.') });
  const nameOf = (id: string) => people.get(id) ?? id;
  const free = [...people].filter(([id]) => id !== executive.ownerUserId && !members.items.some((member) => member.userId === id));

  async function run(act: () => Promise<unknown>) {
    try {
      await act();
      await members.reload();
    } catch (err: unknown) {
      pushToast('error', errorText(err, t('The change could not be saved.')));
    }
  }

  const remove = (member: OfficeMember) => confirm({
    title: t('Remove this person?'),
    message: t('{{person}} can no longer talk to {{name}} or approve for it.', { person: nameOf(member.userId), name: executive.name }),
    confirmLabel: t('Remove'),
    danger: true,
    onConfirm: () => run(() => removeOfficeMember(executive.id, member.userId)),
  });

  return (
    <>
      <AppText muted>
        {executive.ownerUserId
          ? t('{{owner}} is responsible for {{name}} and can always talk to it and approve. Members can talk to it too.', { owner: nameOf(executive.ownerUserId), name: executive.name })
          : t('Everybody in this tenant can talk to {{name}}.', { name: executive.name })}
      </AppText>
      <FieldCard title={t('Members')} testID="executive-members">
        {members.loading ? <AppText muted>{t('Loading...')}</AppText> : null}
        {members.error ? <AppText color="danger" accessibilityRole="alert">{members.error}</AppText> : null}
        {!members.loading && !members.error && members.items.length === 0 ? <AppText muted>{t('No members yet.')}</AppText> : null}
        {members.items.map((member) => (
          <ResourceRow
            key={member.userId}
            title={nameOf(member.userId)}
            subtitle={formatDateTime(member.createdUtc)}
            badge={member.canApprove ? { label: t('May approve'), tone: 'info' } : null}
            actions={canChange ? [{ key: 'remove', label: t('Remove'), icon: 'trash-outline', tone: 'danger', onPress: () => remove(member) }] : []}
            testID={`member-${member.userId}`}
          />
        ))}
        {canChange ? members.items.map((member) => (
          <SwitchRow key={member.userId} label={t('{{name}} may approve', { name: nameOf(member.userId) })} value={member.canApprove} onChange={(value) => void run(() => setOfficeMember(executive.id, member.userId, value))} testID={`member-approve-${member.userId}`} />
        )) : null}
        {members.hasMore ? <Button label={t('Load more')} variant="ghost" onPress={members.loadMore} busy={members.loadingMore} /> : null}
      </FieldCard>
      {canChange && free.length > 0 ? (
        <SelectField label={t('Add a person')} value="" placeholder={t('Choose...')} closeLabel={t('Close')} options={free.map(([id, name]) => ({ value: id, label: name }))} onChange={(id) => void run(() => setOfficeMember(executive.id, id, false))} testID="member-add" />
      ) : null}
      {dialog}
    </>
  );
}

/**
 * An executive's page (/executives/:executiveId?tab=desk): what waits for an answer, whether its work is frozen, its objectives,
 * its team, and who may talk to it. Its conversations are the Executives tab itself.
 */
export function ExecutiveDetailScreen({ id, tab, onTabChange }: { id: string; tab: ExecutiveTab; onTabChange: (tab: ExecutiveTab) => void }) {
  const { t } = useLocale();
  const router = useRouter();
  const viewer = useAuth();
  const { pushToast } = useNotifications();
  const { items } = useApprovals();
  const [placing, setPlacing] = useState(false);
  const [releasing, setReleasing] = useState<Freeze | null>(null);
  const { data, loading, refreshing, error, reload, refresh } = useLoad(() => readDesk(id), [id], { live: ['freeze.', 'employee.', 'proposal.'], fallbackError: t('The desk could not be read.') });
  useReloadOnFocus(reload);
  if (!data) return <DetailPending loading={loading} error={error} onRetry={() => void reload()} />;

  const { executive, freezes, objectives, team } = data;
  const go = (path: string) => router.push(path as Href);
  const owner = viewer.isAdmin || viewer.isTenantAdmin || executive.ownerUserId === viewer.user?.user?.id;
  const waiting = items.filter((item) => item.executiveId === id && (item.kind === INBOX_KINDS.askProposal || item.kind === INBOX_KINDS.cliPermission));
  const names = new Map([executive, ...team].map((employee) => [employee.id, employee.name]));
  const subject = (freeze: Freeze) => [t(FREEZE_SCOPE_TEXT[freeze.scope]), names.get(freeze.scopeId ?? '')].filter(Boolean).join(': ');

  return (
    <DetailBody refreshing={refreshing} onRefresh={() => void refresh()} testID="executive-detail">
      <Stack.Screen options={{ title: executive.name }} />
      <DetailHeader title={executive.name} subtitle={executive.title} badges={<StatusBadge {...employeeStatusBadge(t, executive.status)} />} />
      {error ? <AppText color="danger" accessibilityRole="alert">{error}</AppText> : null}
      <ActionBar>
        <Button label={t('Conversations')} icon="chatbubbles-outline" onPress={() => router.navigate(`/executives/${encodeURIComponent(id)}` as Href)} style={resourceStyles.action} testID="executive-talk" />
        {owner && executive.status !== 'Retired' ? <Button label={t('Freeze')} variant="danger" onPress={() => setPlacing(true)} accessibilityHint={t('Hold its work back until a person releases it.')} style={resourceStyles.action} testID="executive-freeze" /> : null}
        <Button label={t('Open employee page')} variant="secondary" onPress={() => go(employeePath(id))} style={resourceStyles.action} testID="executive-employee" />
      </ActionBar>
      <SegmentedControl<ExecutiveTab>
        label={t('Executive sections')}
        value={tab}
        onChange={onTabChange}
        options={[{ value: 'desk', label: t('Desk'), testID: 'executive-tab-desk' }, { value: 'members', label: t('Members'), testID: 'executive-tab-members' }]}
      />
      {tab === 'members' ? <Members executive={executive} canChange={owner} /> : (
        <>
          <FieldCard title={`${t('Waiting for an answer')} (${waiting.length})`}>
            {waiting.length === 0 ? <AppText muted>{t('Nothing waits for you here.')}</AppText> : <ResourceRow title={t('Needs You')} meta={String(waiting.length)} onPress={() => go(`/inbox?executive=${encodeURIComponent(id)}`)} testID="executive-waiting" />}
          </FieldCard>
          <FieldCard title={t('Freezes')} testID="executive-freezes">
            {freezes.length === 0 ? <AppText muted>{t('Not frozen. Its work goes on.')}</AppText> : freezes.map((freeze) => (
              <ResourceRow key={freeze.id} title={subject(freeze)} subtitle={freeze.reason} meta={canRelease(freeze, viewer) ? t('Release') : null} onPress={canRelease(freeze, viewer) ? () => setReleasing(freeze) : () => go(FREEZES_PATH)} testID={`executive-freeze-${freeze.id}`} />
            ))}
          </FieldCard>
          <FieldCard title={t('Objectives')}>
            {objectives.length === 0 ? <AppText muted>{t('None yet. Open a conversation about an objective, and it appears here.')}</AppText> : objectives.map((objective) => (
              <ResourceRow key={objective.id} title={objective.title} badge={{ label: t(objective.status), tone: statusTone(objective.status) }} onPress={() => go(`/objectives/${encodeURIComponent(objective.id)}`)} />
            ))}
          </FieldCard>
          <FieldCard title={`${t('Team')} (${team.length})`}>
            {team.length === 0 ? <AppText muted>{t('Nobody reports to it yet.')}</AppText> : team.slice(0, TEAM_LIMIT).map((employee) => (
              <ResourceRow key={employee.id} title={employee.name} subtitle={employee.title} badge={employeeStatusBadge(t, employee.status)} onPress={() => go(employeePath(employee.id))} />
            ))}
            {team.length > TEAM_LIMIT ? <AppText muted>{t('and {{count}} more', { count: team.length - TEAM_LIMIT })}</AppText> : null}
          </FieldCard>
        </>
      )}
      {placing ? <PlaceFreezeSheet scopes={['Subtree', 'Employee']} scopeId={id} name={executive.name} onClose={() => setPlacing(false)} onPlaced={() => { setPlacing(false); pushToast('warning', t('Work is frozen.')); void reload(); }} /> : null}
      {releasing ? <ReleaseFreezeSheet freeze={releasing} onClose={() => setReleasing(null)} onReleased={() => { setReleasing(null); void reload(); }} /> : null}
    </DetailBody>
  );
}
