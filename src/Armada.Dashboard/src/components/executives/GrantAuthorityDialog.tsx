import { useEffect, useId, useMemo, useState } from 'react';
import { apiErrorMessage, enumerateChatConnections, enumerateChatLinks, grantAuthority, listFleets, listRegistries, listVessels, previewAuthority } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AuthorityGrantRequest, AuthorityKind, AuthorityPreview, AuthorityScope, Fleet, PackageRegistry, Vessel } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { chatChannelName, DIRECT_CHANNEL } from '../../lib/chat';
import { DEFAULT_HEADCOUNT, GIVEN_PERMISSIONS, grantOf, PERMISSION_TEXT, PLACE_KINDS } from '../../lib/executives';
import { channelScope, OUTWARD_CHANNELS } from '../../lib/publishing';
import { containmentText } from '../../lib/serverWords';
import DialogShell from '../shared/DialogShell';
import ChoiceList from './ChoiceList';

interface GrantAuthorityDialogProps {
  employee: { id: string; name: string };
  /** The kind to start with. */
  kind?: AuthorityKind;
  /** The registry to start with, when it is about publishing. */
  registryId?: string;
  /** Why the form is open, in the reader's language; it is kept with the permission. */
  reason?: string;
  onClose: () => void;
  onGranted: () => void;
}

/** Let an employee do one kind of act without asking: what, where, until when, and what stays unprotected. */
export default function GrantAuthorityDialog({ employee, kind: initialKind = 'Dispatch', registryId, reason = '', onClose, onGranted }: GrantAuthorityDialogProps) {
  const { t } = useLocale();
  const id = useId();
  const [kind, setKind] = useState<AuthorityKind>(initialKind);
  const [anywhere, setAnywhere] = useState(true);
  const [fleetIds, setFleetIds] = useState<string[]>([]);
  const [vesselIds, setVesselIds] = useState<string[]>([]);
  const [registryIds, setRegistryIds] = useState<string[]>(registryId ? [registryId] : []);
  const [repository, setRepository] = useState('');
  const [place, setPlace] = useState('');
  const [channelIds, setChannelIds] = useState<string[]>([]);
  const [channels, setChannels] = useState<{ id: string; name: string }[]>([]);
  const [rate, setRate] = useState('');
  const [afterUntrusted, setAfterUntrusted] = useState(false);
  const [headcount, setHeadcount] = useState(String(DEFAULT_HEADCOUNT));
  const [expires, setExpires] = useState('');
  const [delegable, setDelegable] = useState(false);
  const [note, setNote] = useState(reason);
  const [fleets, setFleets] = useState<Fleet[]>([]);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [registries, setRegistries] = useState<PackageRegistry[]>([]);
  const [preview, setPreview] = useState<AuthorityPreview | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const publishing = kind === 'Publish';
  const posting = kind === 'PostOutward';
  const chatting = kind === 'UseChat';
  const placed = PLACE_KINDS.includes(kind) || publishing;
  const channel = channelScope(repository, place);

  useEffect(() => {
    listAll(listFleets).then((page) => setFleets(page.objects)).catch(() => undefined);
    listAll(listVessels).then((page) => setVessels(page.objects)).catch(() => undefined);
    listAll(listRegistries).then((page) => setRegistries(page.objects)).catch(() => undefined);
  }, []);

  // Where people from outside read, this permission does not count, so those channels are not offered.
  useEffect(() => {
    if (!chatting) return;
    Promise.all([listAll(enumerateChatConnections), listAll(enumerateChatLinks)]).then(([connections, links]) => setChannels([
      ...links.objects.filter((link) => link.channelId !== DIRECT_CHANNEL && !link.hasOutsidePeople).map((link) => ({ id: link.id, name: `${chatChannelName(link, t)} (${connections.objects.find((row) => row.id === link.connectionId)?.name ?? link.connectionId})` })),
      ...connections.objects.map((row) => ({ id: row.id, name: t('Every linked channel of {{name}}', { name: row.name }) })),
    ])).catch(() => undefined);
  }, [chatting, t]);

  // The permission to publish is for vessels, never for a whole fleet.
  const placeFleets = useMemo(() => (publishing ? [] : fleetIds), [publishing, fleetIds]);
  const problem = placed && !anywhere && placeFleets.length + vesselIds.length === 0 ? publishing ? t('Choose a vessel.') : t('Choose where it may work: a fleet, a vessel, or all of them.')
    : kind === 'Hire' && !(/^\d+$/.test(headcount.trim()) && Number(headcount) >= 1) ? t('Enter how many employees it may have, as a number of 1 or more.')
      : publishing && registryIds.length === 0 ? t('Choose the registries it may publish to.')
        : posting && !channel ? t('Name the repository it may post in, such as acme/widgets.')
          : chatting && channelIds.length === 0 ? t('Choose a channel.')
          : (posting || chatting) && (rate.trim() || (posting && afterUntrusted)) && !(/^\d+$/.test(rate.trim()) && Number(rate) >= 1) ? t('Enter how many posts an hour it may make, as a number of 1 or more.') : '';
  const draft = useMemo<AuthorityGrantRequest>(() => {
    const places: AuthorityScope[] = anywhere ? [{ kind: 'Vessel', value: '*' }]
      : [...placeFleets.map((value) => ({ kind: 'Fleet', value })), ...vesselIds.map((value) => ({ kind: 'Vessel', value }))];
    return { ...grantOf(kind, Number(headcount)), ...(placed ? { scopes: publishing ? [...places, ...registryIds.map((value) => ({ kind: 'Registry', value }))] : places } : {}),
      ...(posting ? { scopes: channel ? [{ kind: 'Channel', value: channel }] : [], ratePerHour: rate.trim() ? Number(rate) : null, afterUntrusted } : {}),
      ...(chatting ? { scopes: channelIds.map((value) => ({ kind: 'Channel', value })), ratePerHour: rate.trim() ? Number(rate) : null } : {}), delegable, expiresUtc: expires ? new Date(expires).toISOString() : null };
  }, [kind, placed, anywhere, placeFleets, vesselIds, headcount, delegable, expires, publishing, registryIds, posting, channel, rate, afterUntrusted, chatting, channelIds]);

  useEffect(() => {
    if (problem) { setPreview(null); return undefined; }
    let active = true;
    const timer = window.setTimeout(() => {
      previewAuthority(employee.id, { drafts: [draft] }).then((next) => { if (active) setPreview(next); }).catch(() => { if (active) setPreview(null); });
    }, 250);
    return () => { active = false; window.clearTimeout(timer); };
  }, [employee.id, draft, problem]);

  async function grant() {
    setBusy(true);
    setError('');
    try {
      await grantAuthority(employee.id, { ...draft, reason: note.trim() || null });
      onGranted();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The permission was not given.')));
      setBusy(false);
    }
  }

  const containment = preview?.containment;
  return (
    <DialogShell open title={t('Give {{name}} a permission', { name: employee.name })} subtitle={t('It does this without asking you from now on. You may be asked for your password, and you can take it back at any time.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void grant()} disabled={busy || !!problem}>{busy ? t('Working...') : t('Give permission')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-group">
        <label htmlFor={`${id}-kind`}>{t('What it may do')}</label>
        <select id={`${id}-kind`} value={kind} onChange={(e) => setKind(e.target.value as AuthorityKind)} aria-describedby={`${id}-kind-help`}>
          {GIVEN_PERMISSIONS.map((option) => <option key={option} value={option}>{t(PERMISSION_TEXT[option].name)}</option>)}
        </select>
        <span id={`${id}-kind-help`} className="text-dim form-help">{t(PERMISSION_TEXT[kind].detail)}</span>
      </div>
      {placed && (
        <fieldset className="form-fieldset">
          <legend>{t('Where')}</legend>
          <label className="checkbox-row"><input type="radio" name={`${id}-place`} checked={anywhere} onChange={() => setAnywhere(true)} /> <span>{t('Every vessel')}</span></label>
          <label className="checkbox-row"><input type="radio" name={`${id}-place`} checked={!anywhere} onChange={() => setAnywhere(false)} /> <span>{t('Only the ones I choose')}</span></label>
          {!anywhere && (
            <>
              {!publishing && <ChoiceList legend={t('Fleets')} choices={fleets} selected={fleetIds} onChange={setFleetIds} empty={t('There are no fleets.')} />}
              <ChoiceList legend={t('Vessels')} choices={vessels} selected={vesselIds} onChange={setVesselIds} empty={t('There are no vessels.')} />
            </>
          )}
        </fieldset>
      )}
      {publishing && (
        <ChoiceList legend={t('Registries')} choices={registries} selected={registryIds} onChange={setRegistryIds} empty={t('There are no registries yet. Add one under Delivery, Registries.')} />
      )}
      {posting && (
        <>
          <div className="form-group">
            <label htmlFor={`${id}-repository`}>{t('GitHub repository')}</label>
            <input id={`${id}-repository`} value={repository} placeholder="owner/repository" onChange={(e) => setRepository(e.target.value)} spellCheck={false} />
          </div>
          <div className="form-group">
            <label htmlFor={`${id}-place`}>{t('Where in it')}</label>
            <select id={`${id}-place`} value={place} onChange={(e) => setPlace(e.target.value)}>{OUTWARD_CHANNELS.map((option) => <option key={option.key} value={option.key}>{t(option.text)}</option>)}</select>
          </div>
          <div className="form-group">
            <label htmlFor={`${id}-rate`}>{t('Most posts an hour (optional)')}</label>
            <input id={`${id}-rate`} inputMode="numeric" value={rate} onChange={(e) => setRate(e.target.value)} />
          </div>
          <label className="checkbox-row"><input type="checkbox" checked={afterUntrusted} onChange={(e) => setAfterUntrusted(e.target.checked)} /> <span>{t('Also when it has read text from strangers. Such text can talk it into posting something; without this, you read the post first.')}</span></label>
        </>
      )}
      {chatting && (
        <>
          <ChoiceList legend={t('In which channels?')} choices={channels} selected={channelIds} onChange={setChannelIds} empty={t('No channel is linked where only your own people read. Link one first, under Settings > Integrations > Chat.')} />
          <div className="form-group">
            <label htmlFor={`${id}-pace`}>{t('Most posts an hour in each channel (optional)')}</label>
            <input id={`${id}-pace`} inputMode="numeric" value={rate} onChange={(e) => setRate(e.target.value)} />
          </div>
        </>
      )}
      {kind === 'Hire' && (
        <div className="form-group">
          <label htmlFor={`${id}-headcount`}>{t('Most employees below it')}</label>
          <input id={`${id}-headcount`} inputMode="numeric" value={headcount} onChange={(e) => setHeadcount(e.target.value)} />
        </div>
      )}
      <details>
        <summary>{t('More choices')}</summary>
        <div className="form-group">
          <label htmlFor={`${id}-expires`}>{t('Ends (optional)')}</label>
          <input id={`${id}-expires`} type="datetime-local" value={expires} onChange={(e) => setExpires(e.target.value)} title={t('When the permission ends by itself. Empty: until you take it back.')} />
        </div>
        <label className="checkbox-row"><input type="checkbox" checked={delegable} onChange={(e) => setDelegable(e.target.checked)} /> <span>{t('It may pass this on to employees of its team')}</span></label>
        <div className="form-group">
          <label htmlFor={`${id}-reason`}>{t('Reason (optional)')}</label>
          <input id={`${id}-reason`} value={note} maxLength={500} onChange={(e) => setNote(e.target.value)} />
        </div>
      </details>
      {problem && <p className="text-dim" role="status">{problem}</p>}
      {containment && (
        <div className="alert alert-warning" role="note">
          <strong>{t('What protects your computer')}</strong> {containmentText(t, containment)}
        </div>
      )}
    </DialogShell>
  );
}
