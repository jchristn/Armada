# Alerts

Armada has two kinds of alerts. Prometheus rules tell the people who run the Admiral that something about the server needs a
look. Alerts of an organization tell its owners, in Needs You, that something about their employees does. With this page
you can read both, and have the first kind sent to you.

## Rules for operators

The Docker stack evaluates these rules in Prometheus. They are in `docker/armada/observability/prometheus-rules.yml`, and they need
the [metrics](TELEMETRY.md) to be collected. Prometheus lists them, with what fires now, at http://127.0.0.1:9090/alerts.

| Rule | Fires when | Look at |
|---|---|---|
| `ArmadaLineageFrozen` | A lineage has been frozen for more than an hour, by a guard or a person | The freeze in Armada: release it, or close the lineage ([FREEZES.md](FREEZES.md)) |
| `ArmadaGuardTripsHigh` | Guards tripped more than 20 times in an hour, for ten minutes | Which guard, on the Guards and Freezes dashboard. Agents go in circles, or a limit is too low ([GUARDS.md](GUARDS.md)) |
| `ArmadaWakesLate` | One wake in twenty starts more than a minute late, for ten minutes | `armada doctor`. The limit on wakes at one time, or a lack of free captains, holds them ([STANDING_ORDERS.md](STANDING_ORDERS.md)) |
| `ArmadaA2AAuthenticationFailures` | More than 20 A2A credentials were refused in 15 minutes | The peers and their last use ([PEERS.md](PEERS.md)): one has an old credential, or somebody guesses |
| `ArmadaPushDeliveriesFail` | A push notification of an A2A task was given up in the last hour | The receiver of the caller. It does not know how its task went until it asks |
| `ArmadaNotificationsFail` | A delivery to a notification endpoint was given up in the last hour | The delivery log of the endpoint ([NOTIFICATIONS.md](NOTIFICATIONS.md)) |
| `ArmadaChatConnectionDown` | A connection to Slack or Teams failed more than three times in 30 minutes | `armada doctor`, which names the connection and what to do ([CHAT.md](CHAT.md#when-a-connection-does-not-work)) |
| `ArmadaSecretExpiresSoon` | A secret expires within seven days, or has expired | The Vault. Replace the value; every grant stays |
| `ArmadaRegistryKeyRefused` | A registry refused a key during a release | The key of the registry. Replace it, then retry the release ([PUBLISHING.md](PUBLISHING.md)) |
| `ArmadaInsightsRollupLate` | The numbers of Insights are more than an hour behind the work they count, for ten minutes | `armada doctor`, which reports the lag, and the log of the Admiral |

Change a threshold in the file and restart Prometheus. An upgrade of the compose files brings the shipped file back, so keep
your own rules in a second file and name it under `rule_files` in `prometheus.yml`.

### Be notified

Prometheus finds alerts but does not send them. The compose files have an Alertmanager that does, commented out. To turn it on:

1. In `compose.yaml` (or `compose.split.yaml`), remove the leading `# ` from the `alertmanager` service and from the volume
   `alertmanager-data`.
2. In `observability/prometheus.yml`, do the same for the `alerting` block.
3. In `observability/alertmanager.yml`, add your receiver and name it in `route`. The file has an example for a webhook; the
   [Alertmanager documentation](https://prometheus.io/docs/alerting/latest/configuration/) has mail, Slack, PagerDuty and the
   rest. Keep passwords and tokens in mounted files, not in this one.
4. Run `docker compose up -d`.

The Alertmanager answers at http://127.0.0.1:9093, on this machine only. If you run one already, skip the first step and
name its address in `prometheus.yml`.

## Alerts of an organization

These reach the owner of an organization, the members of its office and the tenant's administrators as `org_alert` items in
Needs You. An alert is a notice: it waits in the list and in the next brief, and it is never pushed to a phone.

| Alert | Opens when | Ends when |
|---|---|---|
| A question waits on a person | An [escalation](ESCALATIONS.md) has waited a day for a person | It is answered, cancelled or passed on |
| A first-pass rate fell | An employee's first-pass rate of the last 30 days is below the interval of the 30 days before. Both periods need eight verified missions, so a short run of bad luck raises nothing | The rate is back inside the interval |
| A manager is at its limit | A manager has as many direct reports as the span limit allows | Somebody leaves the team, or the limit rises |
| A guard keeps tripping | One guard tripped three times on one employee within seven days | Fewer than three trips are left in the last seven days |

Armada checks every 15 minutes. Nobody has to acknowledge an alert: it goes when its condition ends, and the same alert opens
again if the condition comes back. A secret close to its expiry has an item of its own, `key_expiry`, and raises no
alert here.
