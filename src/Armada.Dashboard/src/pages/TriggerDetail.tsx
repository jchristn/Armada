import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, deleteTrigger, getChatLink, getClientBaseUrl, getStandingOrder, getTrigger, updateTrigger } from 'armada-ai-client';
import type { ChatLink, StandingOrder, Trigger } from 'armada-ai-client/types/models';
import EmployeeRef from '../components/employees/EmployeeRef';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import CopyButton from '../components/shared/CopyButton';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import FireLog from '../components/triggers/FireLog';
import TestFireDialog from '../components/triggers/TestFireDialog';
import TriggerFormDialog from '../components/triggers/TriggerFormDialog';
import { SigningSecretDialog } from '../components/triggers/TriggerList';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { permissionName } from '../lib/approvals';
import { chatChannelName, chatConnectionHref } from '../lib/chat';
import { standingOrderHref, TRIGGERS_PATH } from '../lib/standingOrders';
import { GITHUB_EVENTS, hasEvents, INTAKE_ACTION_TEXT, TRIGGER_KIND_TEXT, TRIGGER_TARGET_TEXT, isPrivateAddress, webhookUrl } from '../lib/triggers';
import { useEmployeeName } from '../lib/useEmployeeNames';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { usePlaceNames } from '../lib/usePlaceNames';
import { useUserNames } from '../lib/useUserNames';
import { workChoiceText } from '../lib/workChoice';

/** One trigger: the address to send to, what it starts, how much that work may do, and everything that arrived. */
export default function TriggerDetail() {
  const { t } = useLocale();
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const [trigger, setTrigger] = useState<Trigger | null>(null);
  const [order, setOrder] = useState<StandingOrder | null>(null);
  const [channel, setChannel] = useState<ChatLink | null>(null);
  const userName = useUserNames();
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [editing, setEditing] = useState(false);
  const [testing, setTesting] = useState(false);
  const [asking, setAsking] = useState<'delete' | 'rotate' | null>(null);
  const [secret, setSecret] = useState<string | null>(null);
  const [error, setError] = useState('');
  const [fired, setFired] = useState(0);
  const employeeName = useEmployeeName(trigger?.employeeId);
  const workerName = useEmployeeName(trigger?.workEmployeeId);
  const vesselId = trigger?.vesselId ?? (trigger?.kind === 'Event' ? trigger.filter : null);
  const placeName = usePlaceNames(vesselId ? [{ kind: 'Vessel', value: vesselId }] : []);

  const load = useCallback(async () => {
    try {
      setTrigger(await getTrigger(id));
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The trigger could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { setTrigger(null); void load(); }, [load]);
  useLiveRefresh(['trigger.'], () => void load());
  const orderId = trigger?.standingOrderId ?? null;
  useEffect(() => {
    setOrder(null);
    if (!orderId) return undefined;
    let active = true;
    getStandingOrder(orderId).then((detail) => { if (active) setOrder(detail.order); }).catch(() => undefined);
    return () => { active = false; };
  }, [orderId]);
  const linkId = trigger?.chatLinkId ?? null;
  useEffect(() => {
    setChannel(null);
    if (!linkId) return undefined;
    let active = true;
    getChatLink(linkId).then((found) => { if (active) setChannel(found); }).catch(() => undefined);
    return () => { active = false; };
  }, [linkId]);

  const breadcrumb = [{ label: t('Triggers'), to: TRIGGERS_PATH }, { label: trigger?.name ?? id }];
  if (!trigger) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Trigger')} />
        {problem === 'missing' ? <EmptyState title={t('Trigger not found.')} actions={<Link className="btn btn-primary" to={TRIGGERS_PATH}>{t('Open Triggers')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  const admin = isAdmin || isTenantAdmin;
  const url = webhookUrl(getClientBaseUrl() || window.location.origin, trigger);
  const events = trigger.eventTypes.map((event) => { const known = GITHUB_EVENTS.find((entry) => entry.id === event); return known ? t(known.label) : event; });

  async function change(body: Parameters<typeof updateTrigger>[1], done: string) {
    setAsking(null);
    try {
      const result = await updateTrigger(id, body);
      setTrigger(result.trigger);
      setSecret(result.signingSecret);
      pushToast('success', done);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The trigger could not be saved.')));
    }
  }
  async function remove() {
    setAsking(null);
    try {
      await deleteTrigger(id);
      pushToast('success', t('{{name}} is deleted.', { name: trigger?.name ?? '' }));
      navigate(TRIGGERS_PATH);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The trigger could not be deleted.')));
    }
  }

  return (
    <div className="agent-card-tab">
      <PageHeader breadcrumb={breadcrumb} title={trigger.name} subtitle={t(TRIGGER_KIND_TEXT[trigger.kind]?.detail ?? '')}
        actions={admin && (
          <>
            <button type="button" className="btn btn-primary btn-sm" onClick={() => setTesting(true)}>{t('Test|verb')}</button>
            <button type="button" className="btn btn-sm" onClick={() => setEditing(true)}>{t('Edit')}</button>
            <button type="button" className="btn btn-sm" onClick={() => void change({ enabled: !trigger.enabled }, trigger.enabled ? t('{{name}} is off.', { name: trigger.name }) : t('{{name}} is on.', { name: trigger.name }))}>{trigger.enabled ? t('Turn off') : t('Turn on')}</button>
            <button type="button" className="btn btn-sm btn-danger" onClick={() => setAsking('delete')}>{t('Delete')}</button>
          </>
        )} />
      {problem && <ErrorState message={problem} onRetry={() => void load()} />}
      {url && (
        <section className="card" aria-labelledby="trigger-address">
          <h3 id="trigger-address">{t('Where to send')}</h3>
          <p className="card-address"><code>{url}</code> <CopyButton text={url} /></p>
          {isPrivateAddress(url) && <p>{t('Only this computer or its network can reach this address. A sender elsewhere needs the public address of this Admiral, or the address the proxy gives it.')} <a href="https://github.com/jchristn/Armada/blob/main/docs/TRIGGERS.md#through-the-proxy" target="_blank" rel="noopener noreferrer">{t('Find the address to use')}</a></p>}
          <p>{trigger.hasSigningSecret ? t('Every delivery is signed with the signing secret. Armada showed it once and does not show it again.') : t('This trigger has no signing secret, so it refuses every delivery. Make one.')} {admin && <button type="button" className="btn btn-sm" onClick={() => (trigger.hasSigningSecret ? setAsking('rotate') : void change({ rotateSecret: true }, t('There is a new signing secret.')))}>{t('New signing secret')}</button>}</p>
          {trigger.kind === 'GitHub' ? (
            <>
              <h4>{t('On GitHub')}</h4>
              <ol>
                <li>{t('Open the repository, then Settings, Webhooks, Add webhook.')}</li>
                <li>{t('Paste the address above into Payload URL, and the signing secret into Secret.')}</li>
                <li>{t('Set Content type to application/json.')}</li>
                <li>{t('Choose these events, then save: {{events}}.', { events: (events.length ? events : GITHUB_EVENTS.map((event) => t(event.label))).join(', ') })}</li>
              </ol>
              <p className="text-dim">{t('GitHub must be able to reach this address. Right after you save, it sends a first delivery that appears in the log as passed over.')}</p>
            </>
          ) : <p><a href="https://github.com/jchristn/Armada/blob/main/docs/TRIGGERS.md#signing-a-delivery" target="_blank" rel="noopener noreferrer">{t('How to sign a delivery, with examples')}</a></p>}
        </section>
      )}
      <section className="card" aria-labelledby="trigger-starts">
        <h3 id="trigger-starts">{t('What this trigger does')}</h3>
        <dl className="approval-facts">
          <div><dt>{t('Status')}</dt><dd><StatusBadge status={trigger.enabled ? 'Active' : 'Disabled'} title={trigger.enabled ? t('It starts work when something arrives.') : t('It starts nothing until somebody turns it on.')} /></dd></div>
          {hasEvents(trigger.kind) && <div><dt>{t('Events')}</dt><dd>{events.join(', ') || t('All of them')}</dd></div>}
          {trigger.chatLinkId && <div><dt>{t('Channel')}</dt><dd>{channel ? <Link to={chatConnectionHref(channel.connectionId)}>{chatChannelName(channel, t)}</Link> : trigger.chatLinkId}</dd></div>}
          {trigger.chatSender && <div><dt>{t('Person')}</dt><dd>{userName(trigger.chatSender) ?? trigger.chatSender}</dd></div>}
          {trigger.filter && <div><dt>{trigger.kind === 'GitHub' ? t('Repository') : trigger.kind === 'Chat' ? t('Words') : t('Vessel')}</dt><dd>{trigger.kind === 'Chat' ? trigger.filter : placeName({ kind: 'Vessel', value: trigger.filter }) ?? trigger.filter}</dd></div>}
          <div><dt>{t('Starts')}</dt><dd>{t(TRIGGER_TARGET_TEXT[trigger.targetKind]?.name ?? trigger.targetKind)}{trigger.intakeAction && `: ${t(INTAKE_ACTION_TEXT[trigger.intakeAction])}`}{trigger.standingOrderId && <>: <Link to={standingOrderHref(trigger.standingOrderId)}>{order?.definition.title ?? trigger.standingOrderId}</Link></>}</dd></div>
          <div><dt>{t('Employee')}</dt><dd><EmployeeRef name={employeeName ?? trigger.employeeId} id={trigger.employeeId} /></dd></div>
          {(trigger.workEmployeeId || trigger.workDuty) && <div><dt>{t('Who does the work')}</dt><dd>{workChoiceText(t, { pipeline: '', employee: trigger.workEmployeeId ?? '', duty: trigger.workDuty ?? null }, () => workerName)}</dd></div>}
          {trigger.vesselId && <div><dt>{t('Vessel')}</dt><dd><Link to={`/vessels/${encodeURIComponent(trigger.vesselId)}`}>{placeName({ kind: 'Vessel', value: trigger.vesselId }) ?? trigger.vesselId}</Link></dd></div>}
          <div><dt>{t('Without asking')}</dt><dd>{trigger.authorityKinds.map((kind) => permissionName(t, kind)).join(', ') || t('Nothing. The work can read and answer, and asks you before anything else.')}</dd></div>
          {trigger.labelMappings.length > 0 && <div><dt>{t('Labels')}</dt><dd>{trigger.labelMappings.map((mapping) => `${mapping.label}: ${[mapping.kind && t(mapping.kind), mapping.priority].filter(Boolean).join(', ')}`).join('; ')}</dd></div>}
          <div><dt>{t('At most in a minute')}</dt><dd>{trigger.ratePerMinute}</dd></div>
        </dl>
      </section>
      <section className="card" aria-labelledby="trigger-log">
        <h3 id="trigger-log">{t('Log')}</h3>
        <FireLog triggerId={trigger.id} version={fired} />
      </section>
      {editing && <TriggerFormDialog trigger={trigger} onClose={() => setEditing(false)} onSaved={(saved, value) => { setEditing(false); setTrigger(saved); setSecret(value); pushToast('success', t('{{name}} is saved.', { name: saved.name })); }} />}
      {testing && <TestFireDialog trigger={trigger} onClose={() => setTesting(false)} onFired={() => setFired((value) => value + 1)} />}
      {secret && <SigningSecretDialog trigger={trigger} secret={secret} onClose={() => setSecret(null)} />}
      <ConfirmDialog open={asking === 'delete'} title={t('Delete {{name}}?', { name: trigger.name })} message={t('Its address and its signing secret stop working at once. Work that it started goes on.')} confirmLabel={t('Delete')} danger onCancel={() => setAsking(null)} onConfirm={() => void remove()} />
      <ConfirmDialog open={asking === 'rotate'} title={t('Make a new signing secret?')} message={t('The old one stops working at once. Deliveries are refused until the sender has the new one.')} confirmLabel={t('New signing secret')} danger onCancel={() => setAsking(null)} onConfirm={() => void change({ rotateSecret: true }, t('There is a new signing secret.'))} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
