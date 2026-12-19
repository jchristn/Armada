namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Receives what arrives at a trigger (AG-5.7): a webhook or GitHub delivery to its endpoint, or an Armada event. It checks
    /// in order whether the trigger is on, within its rate, the body small enough, the signature right and the delivery new;
    /// records every delivery as a fire; and leaves an accepted one Waiting for <see cref="TriggerDispatcher"/>. An intake
    /// rule's objective is written here, at once, so the same issue sent twice updates one objective. Thread safe.
    /// </summary>
    public sealed class TriggerReceiver
    {
        #region Public-Members

        /// <summary>
        /// The largest body a trigger takes: 256 KiB.
        /// </summary>
        public const int MaxBodyBytes = 256 * 1024;

        /// <summary>
        /// Called with every fire recorded, for the WebSocket and the dispatcher. Null for none.
        /// </summary>
        public Action<TriggerFire>? OnFire { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[TriggerReceiver] ";
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions();
        private readonly DatabaseDriver _Database;
        private readonly ISecretStore _Secrets;
        private readonly ArmadaSettings _Settings;
        private readonly TriggerRateLimiter _Rate;
        private readonly TriggerIntake? _Intake;
        private readonly TimeProvider _Time;
        private readonly LoggingModule? _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="secrets">Secret store, which holds each trigger's signing secret.</param>
        /// <param name="settings">Settings, for hosted mode.</param>
        /// <param name="rate">Rate limiter.</param>
        /// <param name="intake">Intake rules, or null when objectives are not written.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <param name="logging">Logging, or null.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public TriggerReceiver(DatabaseDriver database, ISecretStore secrets, ArmadaSettings settings, TriggerRateLimiter rate, TriggerIntake? intake = null, TimeProvider? time = null, LoggingModule? logging = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Rate = rate ?? throw new ArgumentNullException(nameof(rate));
            _Intake = intake;
            _Time = time ?? TimeProvider.System;
            _Logging = logging;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Receive a delivery posted to a trigger's endpoint. Nobody is signed in: the signature is the proof.
        /// </summary>
        /// <param name="triggerId">The trigger in the address.</param>
        /// <param name="inbound">What was posted.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The receipt.</returns>
        /// <exception cref="ArgumentNullException">The delivery is null.</exception>
        public async Task<TriggerReceipt> ReceiveAsync(string triggerId, TriggerInbound inbound, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(inbound);
            Trigger? trigger = String.IsNullOrWhiteSpace(triggerId) ? null : await _Database.Triggers.ReadByIdAsync(triggerId.Trim(), token).ConfigureAwait(false);
            if (trigger == null || !trigger.TakesDeliveries)
                return new TriggerReceipt { Outcome = TriggerFireOutcomeEnum.Ignored, StatusCode = 404, Message = "No trigger receives deliveries at this address." };

            string eventName = trigger.Kind == TriggerKindEnum.GitHub ? Clip(inbound.GitHubEvent, 64) ?? "unknown" : "webhook";
            long size = Math.Max(inbound.Body.LongLength, inbound.DeclaredLength ?? 0);
            if (!trigger.Enabled)
                return await RefuseAsync(trigger, eventName, size, TriggerFireOutcomeEnum.Disabled, 403, "TriggerDisabled", "The trigger is turned off.", token).ConfigureAwait(false);
            if (!_Rate.TryAcquire(trigger, _Settings.HostedMode))
                return await RefuseAsync(trigger, eventName, size, TriggerFireOutcomeEnum.RateLimited, 429, "SlowDown", "The trigger received more than its rate of deliveries this minute.", token).ConfigureAwait(false);
            if (size > MaxBodyBytes)
                return await RefuseAsync(trigger, eventName, size, TriggerFireOutcomeEnum.TooLarge, 413, "PayloadTooLarge", "The body is larger than 256 KiB.", token).ConfigureAwait(false);

            string? secret = String.IsNullOrEmpty(trigger.SecretId) ? null : await _Secrets.UseAsync(trigger.TenantId, trigger.SecretId, token).ConfigureAwait(false);
            string? reason;
            bool signed;
            string? deliveryId;
            if (secret == null)
            {
                signed = false;
                reason = "The trigger has no signing secret. Rotate its secret to set one.";
                deliveryId = null;
            }
            else if (trigger.Kind == TriggerKindEnum.GitHub)
            {
                signed = TriggerSignature.VerifyGitHub(inbound.GitHubSignature, inbound.Body, secret, out reason);
                deliveryId = Clip(inbound.GitHubDelivery, 128) ?? SignaturePart(inbound.GitHubSignature, "sha256=");
            }
            else
            {
                signed = TriggerSignature.VerifyArmada(inbound.ArmadaSignature, inbound.Body, secret, _Time.GetUtcNow().UtcDateTime, out reason);
                deliveryId = SignaturePart(inbound.ArmadaSignature, "v1=");
            }

            if (!signed)
                return await RefuseAsync(trigger, eventName, size, TriggerFireOutcomeEnum.BadSignature, 401, "BadSignature", reason ?? "The signature does not match.", token).ConfigureAwait(false);
            if (deliveryId != null && await _Database.TriggerFires.ExistsDeliveryAsync(trigger.Id, deliveryId, token).ConfigureAwait(false))
                return await RefuseAsync(trigger, eventName, size, TriggerFireOutcomeEnum.Replayed, 200, "Replayed", "The trigger already received this delivery.", token).ConfigureAwait(false);

            TriggerDelivery delivery = trigger.Kind == TriggerKindEnum.GitHub
                ? TriggerDeliveryReader.ReadGitHub(trigger, inbound.GitHubEvent, inbound.Body)
                : TriggerDeliveryReader.ReadWebhook(inbound.Body);
            return await AcceptAsync(trigger, delivery, deliveryId, Encoding.UTF8.GetString(inbound.Body), (int)size, false, LineageTrace.Accept(inbound.TraceParent), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Receive an Armada event for an Event trigger. A trigger receives each event once.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="armadaEvent">The event.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The receipt, or null when the trigger does not take the event.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task<TriggerReceipt?> ReceiveEventAsync(Trigger trigger, ArmadaEvent armadaEvent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(armadaEvent);
            if (!trigger.Enabled || trigger.Kind != TriggerKindEnum.Event) return null;
            if (!String.Equals(trigger.TenantId, armadaEvent.TenantId, StringComparison.Ordinal)) return null;
            TriggerDelivery delivery = TriggerDeliveryReader.ReadEvent(trigger, armadaEvent);
            if (delivery.IgnoredBecause != null) return null;
            if (await _Database.TriggerFires.ExistsDeliveryAsync(trigger.Id, armadaEvent.Id, token).ConfigureAwait(false)) return null;
            string payload = JsonSerializer.Serialize(armadaEvent, _Json);
            if (!_Rate.TryAcquire(trigger, _Settings.HostedMode))
                return await RefuseAsync(trigger, armadaEvent.EventType, payload.Length, TriggerFireOutcomeEnum.RateLimited, 429, "SlowDown", "The trigger received more than its rate of events this minute.", token).ConfigureAwait(false);
            return await AcceptAsync(trigger, delivery, armadaEvent.Id, payload, Encoding.UTF8.GetByteCount(payload), false, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Receive a message of a chat for a Chat trigger. A trigger receives each message once.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="message">The message, as stored.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the trigger took it, now or before.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task<bool> ReceiveChatAsync(Trigger trigger, ChatEvent message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(message);
            if (!trigger.Enabled || trigger.Kind != TriggerKindEnum.Chat) return false;
            if (!String.Equals(trigger.TenantId, message.TenantId, StringComparison.Ordinal)) return false;
            TriggerDelivery delivery = TriggerDeliveryReader.ReadChat(trigger, message);
            if (delivery.IgnoredBecause != null) return false;
            if (await _Database.TriggerFires.ExistsDeliveryAsync(trigger.Id, message.Id, token).ConfigureAwait(false)) return true;
            string payload = JsonSerializer.Serialize(message, _Json);
            if (!_Rate.TryAcquire(trigger, _Settings.HostedMode))
            {
                await RefuseAsync(trigger, "message", payload.Length, TriggerFireOutcomeEnum.RateLimited, 429, "SlowDown", "The trigger received more than its rate of messages this minute.", token).ConfigureAwait(false);
                return false;
            }

            await AcceptAsync(trigger, delivery, message.Id, payload, Encoding.UTF8.GetByteCount(payload), false, null, token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Record a test delivery that a person asked to fire: it skips the signature, the rate and the replay checks.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="delivery">What the sample says.</param>
        /// <param name="payload">The sample.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The receipt.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public Task<TriggerReceipt> ReceiveTestAsync(Trigger trigger, TriggerDelivery delivery, string payload, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(delivery);
            ArgumentNullException.ThrowIfNull(payload);
            return AcceptAsync(trigger, delivery, null, payload, Encoding.UTF8.GetByteCount(payload), true, null, token);
        }

        #endregion

        #region Private-Methods

        private async Task<TriggerReceipt> AcceptAsync(Trigger trigger, TriggerDelivery delivery, string? deliveryId, string payload, int size, bool isTest, string? traceParent, CancellationToken token)
        {
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            TriggerFire fire = NewFire(trigger, delivery.EventName, size, now);
            fire.IsTest = isTest;
            fire.TraceParent = traceParent;
            fire.DeliveryId = deliveryId;
            fire.Action = Clip(delivery.Action, 64);
            fire.SourceId = Clip(delivery.SourceId, 256);
            fire.Summary = delivery.Summary;
            fire.Payload = payload;
            WorkAttribution whose = await EmployeeAttribution.OfAsync(_Database, await _Database.Employees.ReadAsync(trigger.TenantId, trigger.EmployeeId, token).ConfigureAwait(false), WorkTriggerKindEnum.Event, null, token).ConfigureAwait(false);
            fire.EmployeeId = trigger.EmployeeId;
            fire.RevisionId = whose.RevisionId;
            fire.ExecutiveId = whose.ExecutiveId;
            if (delivery.IgnoredBecause != null)
            {
                fire.Outcome = TriggerFireOutcomeEnum.Ignored;
                fire.Result = TriggerFireResultEnum.Skipped;
                fire.ResultMessage = delivery.IgnoredBecause;
                fire.Payload = null;
                return await RecordAsync(trigger, fire, 200, null, delivery.IgnoredBecause, token).ConfigureAwait(false);
            }

            fire.Outcome = TriggerFireOutcomeEnum.Accepted;
            fire.Result = TriggerFireResultEnum.Waiting;
            if (_Intake != null && trigger.TargetKind == TriggerTargetKindEnum.IntakeRule && trigger.IntakeAction == TriggerIntakeActionEnum.CreateObjective && delivery.SourceType != null)
            {
                try
                {
                    TriggerIntakeResult intake = await _Intake.UpsertAsync(trigger, delivery, null, token).ConfigureAwait(false);
                    fire.ObjectiveId = intake.Objective.Id;
                    fire.StartedKind = TriggerStartKindEnum.Objective;
                    fire.StartedId = intake.Objective.Id;
                }
                catch (InvalidOperationException ex)
                {
                    fire.Result = TriggerFireResultEnum.Failed;
                    fire.ResultMessage = ex.Message;
                }
            }

            try
            {
                return await RecordAsync(trigger, fire, 202, null, "Accepted.", token).ConfigureAwait(false);
            }
            catch (DuplicateEntityException)
            {
                // Two copies of one delivery raced past the check; the unique index kept the first.
                fire.Id = Constants.IdGenerator.GenerateKSortable(Constants.TriggerFireIdPrefix, 24);
                fire.DeliveryId = null;
                fire.Outcome = TriggerFireOutcomeEnum.Replayed;
                fire.Result = null;
                fire.Payload = null;
                return await RecordAsync(trigger, fire, 200, "Replayed", "The trigger already received this delivery.", token).ConfigureAwait(false);
            }
        }

        private async Task<TriggerReceipt> RefuseAsync(Trigger trigger, string eventName, long size, TriggerFireOutcomeEnum outcome, int status, string code, string message, CancellationToken token)
        {
            TriggerFire fire = NewFire(trigger, eventName, (int)Math.Min(size, Int32.MaxValue), _Time.GetUtcNow().UtcDateTime);
            fire.Outcome = outcome;
            fire.ResultMessage = message;
            fire.Summary = message;
            return await RecordAsync(trigger, fire, status, code, message, token).ConfigureAwait(false);
        }

        private async Task<TriggerReceipt> RecordAsync(Trigger trigger, TriggerFire fire, int status, string? code, string message, CancellationToken token)
        {
            await _Database.TriggerFires.CreateAsync(fire, token).ConfigureAwait(false);
            if (!fire.IsTest) await _Database.Triggers.RecordFiredAsync(trigger.Id, fire.CreatedUtc, fire.Outcome, token).ConfigureAwait(false);
            TriggerTelemetry.Count(trigger.Kind, fire.Outcome);
            if (fire.Outcome != TriggerFireOutcomeEnum.Accepted) _Logging?.Debug(_Header + trigger.Id + " " + fire.Outcome + ": " + message);
            try
            {
                OnFire?.Invoke(fire);
            }
            catch (Exception ex)
            {
                _Logging?.Warn(_Header + "fire listener failed: " + ex.Message);
            }

            return new TriggerReceipt { Outcome = fire.Outcome, StatusCode = status, Code = code, FireId = fire.Id, Message = message };
        }

        private static TriggerFire NewFire(Trigger trigger, string eventName, int size, DateTime now)
        {
            return new TriggerFire
            {
                TenantId = trigger.TenantId,
                TriggerId = trigger.Id,
                Kind = trigger.Kind,
                EventName = Clip(eventName, 64),
                PayloadBytes = size,
                CreatedUtc = now,
                TriggerKind = WorkTriggerKindEnum.Event
            };
        }

        private static string? SignaturePart(string? header, string prefix)
        {
            if (String.IsNullOrEmpty(header)) return null;
            foreach (string part in header.Split(','))
            {
                string item = part.Trim();
                if (item.StartsWith(prefix, StringComparison.Ordinal)) return Clip(item.Substring(prefix.Length).ToLowerInvariant(), 128);
            }

            return null;
        }

        private static string? Clip(string? text, int length)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            string trimmed = text.Trim();
            return trimmed.Length <= length ? trimmed : trimmed.Substring(0, length);
        }

        #endregion
    }
}
