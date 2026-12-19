import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApiError, cancelSubscription, changePlan, getSubscription, listPlans, resumeSubscription } from '../api/client';
import type { Plan, Subscription as SubscriptionData } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { Meter } from '../components/Meter';
import { PageHeader } from '../components/PageHeader';
import { StatusTag } from '../components/StatusTag';
import { UsageRows } from '../components/UsageRows';
import { useSession } from '../context/SessionContext';
import { errorMessage, formatDate, formatMoney, formatNumber } from '../lib/format';

function priceText(plan: Plan): string {
  return plan.MonthlyPriceCents > 0 ? `${formatMoney(plan.MonthlyPriceCents, plan.Currency)} a month` : 'Free';
}

function limitText(value: number | null | undefined, unit = ''): string {
  return value === null || value === undefined ? 'No limit' : `${value}${unit}`;
}

export function Subscription() {
  const { session, config, refresh } = useSession();
  const admin = Boolean(session?.IsTenantAdmin);
  const billing = Boolean(config?.BillingEnabled);
  const [sub, setSub] = useState<SubscriptionData | null>(null);
  const [plans, setPlans] = useState<Plan[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [needsCard, setNeedsCard] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [confirm, setConfirm] = useState<{ kind: 'change'; plan: Plan } | { kind: 'cancel' } | null>(null);

  const load = useCallback(async () => {
    try {
      const [s, p] = await Promise.all([getSubscription(), listPlans().catch(() => [] as Plan[])]);
      setSub(s);
      setPlans(p);
    } catch (err) {
      setError(errorMessage(err));
    }
  }, []);

  useEffect(() => { load(); }, [load]);

  async function run(action: () => Promise<SubscriptionData>) {
    setBusy(true);
    setError(null);
    setNeedsCard(null);
    try {
      setSub(await action());
      setConfirm(null);
      await refresh();
    } catch (err) {
      setConfirm(null);
      if (err instanceof ApiError && err.status === 402) setNeedsCard(err.message);
      else setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  if (!sub) return error ? <Alert tone="error">{error}</Alert> : <Loading />;

  const current = plans.find((p) => p.Name === sub.PlanName);
  const e = sub.Entitlements;
  const u = sub.Usage;
  const choices = plans.filter((p) => p.Public || p.Name === sub.PlanName);

  return (
    <div className="stack">
      <PageHeader title="Subscription" />
      {error && <Alert tone="error">{error}</Alert>}
      {needsCard && (
        <Alert tone="warning">
          {needsCard} <Link to="/billing/payment-methods?return=/subscription">Add a card</Link>, then choose the plan again.
        </Alert>
      )}

      <section className="card" aria-labelledby="sub-summary">
        <h2 id="sub-summary">Current plan</h2>
        <dl className="details">
          <dt>Plan</dt><dd>{current?.DisplayName ?? sub.PlanName}{current && current.MonthlyPriceCents > 0 ? ` (${priceText(current)})` : ''}</dd>
          <dt>Status</dt><dd><StatusTag value={sub.Status} /></dd>
          {sub.CurrentPeriodEndUtc && <><dt>{sub.CancelAtPeriodEnd ? 'Ends' : 'Renews'}</dt><dd>{formatDate(sub.CurrentPeriodEndUtc)}</dd></>}
        </dl>
        {sub.CancelAtPeriodEnd && <Alert tone="warning">The subscription is cancelled and ends on {formatDate(sub.CurrentPeriodEndUtc)}.</Alert>}
        {admin && billing && (
          <div className="form-actions">
            {sub.CancelAtPeriodEnd
              ? <button type="button" className="btn btn-primary" disabled={busy} onClick={() => run(resumeSubscription)}>Resume subscription</button>
              : sub.Status !== 'Canceled' && (current?.MonthlyPriceCents ?? 1) > 0 && (
                <button type="button" className="btn" disabled={busy} onClick={() => setConfirm({ kind: 'cancel' })}>Cancel subscription</button>
              )}
          </div>
        )}
        {!admin && <p className="dim small">Only a tenant admin can change the plan.</p>}
      </section>

      <section className="card" aria-labelledby="sub-usage">
        <h2 id="sub-usage">Usage and limits</h2>
        {!u && !admin && <p className="dim small">What the account uses is shown to a tenant admin.</p>}
        <div className="meters">
          <Meter label="Users" used={u?.Users} limit={e?.MaxUsers} />
          <Meter label="Captains" used={u?.Captains} limit={e?.MaxCaptains} />
          <Meter label="Harbors" used={u?.Harbors} limit={e?.MaxHarbors} />
          <Meter label="Vessels" used={u?.Vessels} limit={e?.MaxVessels} />
          <Meter label="Employees" used={u?.Employees} limit={e?.MaxEmployees} />
          <Meter label="Executives" used={u?.Executives} limit={e?.MaxExecutives} />
          <Meter label="Artifact storage" used={u?.ArtifactStorageBytes} limit={e?.MaxArtifactStorageBytes} unit="bytes" />
          <Meter label="Scratch workspace storage" used={u?.ScratchStorageBytes} limit={e?.MaxScratchStorageBytes} unit="bytes" />
          <Meter label="Tool servers" used={u?.ToolServers} limit={e?.MaxToolServers} />
          <Meter label="Secrets" used={u?.Secrets} limit={e?.MaxSecrets} />
          <Meter label="Registries" used={u?.Registries} limit={e?.MaxRegistries} />
        </div>
        <dl className="details">
          <dt>Missions at once</dt><dd>{limitText(e?.MaxConcurrentMissions)}</dd>
          <dt>Standing orders</dt><dd>{limitText(e?.MaxStandingOrders)}</dd>
          <UsageRows usage={u} entitlements={e} />
          <dt>Triggers</dt><dd>{limitText(e?.MaxTriggers)}</dd>
          <dt>History kept</dt><dd>{limitText(e?.RetentionDays, ' days')}</dd>
          {u && <><dt>Missions, last 30 days</dt><dd>{formatNumber(u.MissionsInRange)}</dd></>}
          {u && <><dt>Releases, last 30 days</dt><dd>{formatNumber(u.ReleasesInRange ?? 0)}</dd></>}
          {u && <><dt>Tokens, last 30 days</dt><dd>{formatNumber(u.InputTokensInRange)} in, {formatNumber(u.OutputTokensInRange)} out</dd></>}
        </dl>
      </section>

      {choices.length > 0 && (
        <section className="card" aria-labelledby="sub-plans">
          <h2 id="sub-plans">Plans</h2>
          {admin && !billing && <p className="dim small">While billing is not enabled, plan changes are made by Armada staff.</p>}
          <div className="plan-grid">
            {choices.map((plan) => {
              const isCurrent = plan.Name === sub.PlanName;
              return (
                <div key={plan.Name} className={`plan${isCurrent ? ' plan-current' : ''}`}>
                  <h3>{plan.DisplayName}</h3>
                  <p className="plan-price">{priceText(plan)}</p>
                  {plan.Description && <p className="dim small">{plan.Description}</p>}
                  {plan.Entitlements && (
                    <ul className="plan-limits small">
                      <li>Users: {limitText(plan.Entitlements.MaxUsers)}</li>
                      <li>Captains: {limitText(plan.Entitlements.MaxCaptains)}</li>
                      <li>Harbors: {limitText(plan.Entitlements.MaxHarbors)}</li>
                      <li>Vessels: {limitText(plan.Entitlements.MaxVessels)}</li>
                      <li>Employees: {limitText(plan.Entitlements.MaxEmployees)}</li>
                      <li>Executives: {limitText(plan.Entitlements.MaxExecutives)}</li>
                      <li>Missions at once: {limitText(plan.Entitlements.MaxConcurrentMissions)}</li>
                      <li>Standing orders: {limitText(plan.Entitlements.MaxStandingOrders)}</li>
                      <li>Wakes per day: {limitText(plan.Entitlements.MaxWakesPerDay)}</li>
                      <li>Triggers: {limitText(plan.Entitlements.MaxTriggers)}</li>
                      <li>Tool servers: {limitText(plan.Entitlements.MaxToolServers)}</li>
                    </ul>
                  )}
                  {isCurrent
                    ? <span className="tag tag-info">Current plan</span>
                    : admin && billing && (
                      <button type="button" className="btn btn-primary btn-sm" disabled={busy} onClick={() => setConfirm({ kind: 'change', plan })}>
                        Switch to {plan.DisplayName}
                      </button>
                    )}
                </div>
              );
            })}
          </div>
        </section>
      )}

      {confirm?.kind === 'change' && (
        <ConfirmDialog title={`Switch to ${confirm.plan.DisplayName}?`} confirmLabel="Switch plan" busy={busy}
          onConfirm={() => run(() => changePlan(confirm.plan.Name))} onCancel={() => setConfirm(null)}>
          {confirm.plan.MonthlyPriceCents > 0
            ? <p>The new plan costs {priceText(confirm.plan)} and its limits apply at once. Our payment provider prorates the difference.</p>
            : <p>This plan costs nothing. Its limits apply at once, and the paid subscription ends now.</p>}
        </ConfirmDialog>
      )}
      {confirm?.kind === 'cancel' && (
        <ConfirmDialog title="Cancel the subscription?" confirmLabel="Cancel subscription" cancelLabel="Keep subscription" danger busy={busy}
          onConfirm={() => run(cancelSubscription)} onCancel={() => setConfirm(null)}>
          <p>It stays active until {formatDate(sub.CurrentPeriodEndUtc) || 'the end of the period'}, then the account is suspended. You can resume before then.</p>
          {choices.some((p) => p.Public && p.MonthlyPriceCents === 0) && <p>To go on without paying, keep it for now and switch to the free plan below.</p>}
        </ConfirmDialog>
      )}
    </div>
  );
}
