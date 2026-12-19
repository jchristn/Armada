namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// How each tier and kind of Needs You item reaches a person (AG-5.12): a push now, held for the next brief, or in the app
    /// only, and quiet hours in their own time zone that only the first tier breaks, and only when they allow it. A kind's
    /// choice wins over its tier's, and the tier's over the default: a push for the first two tiers and the brief for notices.
    /// A phone's own category switches still apply after this, to that phone.
    /// </summary>
    public sealed class DeliveryPreferenceService
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public DeliveryPreferenceService(DatabaseDriver database, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The default way a tier reaches a person.
        /// </summary>
        /// <param name="tier">Tier.</param>
        /// <returns>A push for work that waits and for requests and failures; the brief for notices.</returns>
        public static DeliveryModeEnum DefaultFor(InboxTierEnum tier)
        {
            return tier == InboxTierEnum.Notice ? DeliveryModeEnum.HeldForBrief : DeliveryModeEnum.PushNow;
        }

        /// <summary>
        /// A person's choices, with every tier filled in (a tier they did not choose shows its default).
        /// </summary>
        /// <param name="userId">User id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The choices.</returns>
        /// <exception cref="ArgumentNullException">Thrown when userId is null.</exception>
        public async Task<DeliveryPreferences> ReadAsync(string userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(userId);
            DeliveryPreferences stored = await _Database.DeliveryPreferences.ReadAsync(userId, token).ConfigureAwait(false);
            stored.UserId = userId;
            List<DeliveryTierPreference> tiers = new List<DeliveryTierPreference>();
            foreach (InboxTierEnum tier in Enum.GetValues<InboxTierEnum>())
            {
                DeliveryTierPreference? chosen = stored.Tiers.FirstOrDefault(t => t.Tier == tier);
                tiers.Add(chosen ?? new DeliveryTierPreference { Tier = tier, Mode = DefaultFor(tier), IsDefault = true });
            }

            stored.Tiers = tiers;
            return stored;
        }

        /// <summary>
        /// Replace a person's choices. A tier marked IsDefault, or left out, follows the default.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="userId">User id.</param>
        /// <param name="preferences">The choices.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The choices as stored.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a kind, a time zone or a time is not known.</exception>
        public async Task<DeliveryPreferences> ReplaceAsync(string tenantId, string userId, DeliveryPreferences preferences, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenantId);
            ArgumentNullException.ThrowIfNull(userId);
            ArgumentNullException.ThrowIfNull(preferences);
            DeliveryPreferences clean = new DeliveryPreferences { UserId = userId };
            foreach (DeliveryTierPreference tier in preferences.Tiers ?? new List<DeliveryTierPreference>())
            {
                if (tier == null || tier.IsDefault) continue;
                if (clean.Tiers.Any(t => t.Tier == tier.Tier)) throw new ArgumentException("Tier " + tier.Tier + " is listed twice.");
                clean.Tiers.Add(new DeliveryTierPreference { Tier = tier.Tier, Mode = tier.Mode });
            }

            foreach (DeliveryKindPreference kind in preferences.Kinds ?? new List<DeliveryKindPreference>())
            {
                if (kind == null) continue;
                if (InboxKindCatalog.Find(kind.Kind) == null) throw new ArgumentException("Unknown Needs You kind " + kind.Kind + ".");
                if (clean.Kinds.Any(k => k.Kind == kind.Kind)) throw new ArgumentException("Kind " + kind.Kind + " is listed twice.");
                clean.Kinds.Add(new DeliveryKindPreference { Kind = kind.Kind, Mode = kind.Mode });
            }

            if (preferences.QuietHours != null)
            {
                QuietHours quiet = preferences.QuietHours;
                ZoneOf(quiet.TimeZone);
                MinutesOf(quiet.Start, "Start");
                MinutesOf(quiet.End, "End");
                clean.QuietHours = new QuietHours { TimeZone = quiet.TimeZone.Trim(), Start = quiet.Start.Trim(), End = quiet.End.Trim(), FirstTierBreaks = quiet.FirstTierBreaks };
            }

            await _Database.DeliveryPreferences.ReplaceAsync(tenantId, clean, token).ConfigureAwait(false);
            return await ReadAsync(userId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// How an item of a kind reaches a person now.
        /// </summary>
        /// <param name="userId">User id.</param>
        /// <param name="kind">Needs You kind, or a push kind that is not one (which follows quiet hours only).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decision.</returns>
        /// <exception cref="ArgumentNullException">Thrown when userId is null.</exception>
        public async Task<DeliveryDecision> DecideAsync(string userId, string? kind, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(userId);
            DeliveryPreferences preferences = await _Database.DeliveryPreferences.ReadAsync(userId, token).ConfigureAwait(false);
            return Decide(preferences, kind, _Time.GetUtcNow().UtcDateTime);
        }

        /// <summary>
        /// How an item of a kind reaches a person at a time, from their choices.
        /// </summary>
        /// <param name="preferences">The person's stored choices.</param>
        /// <param name="kind">Needs You kind, or another push kind.</param>
        /// <param name="nowUtc">Now, UTC.</param>
        /// <returns>The decision.</returns>
        /// <exception cref="ArgumentNullException">Thrown when preferences is null.</exception>
        public static DeliveryDecision Decide(DeliveryPreferences preferences, string? kind, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(preferences);
            InboxKind? known = InboxKindCatalog.Find(kind);
            DeliveryDecision decision = new DeliveryDecision { Mode = DeliveryModeEnum.PushNow, Reason = "Not a Needs You kind: pushed." };
            InboxTierEnum? tier = known?.Tier;
            if (known != null)
            {
                DeliveryKindPreference? byKind = preferences.Kinds.FirstOrDefault(k => String.Equals(k.Kind, known.Name, StringComparison.Ordinal));
                DeliveryTierPreference? byTier = preferences.Tiers.FirstOrDefault(t => t.Tier == known.Tier && !t.IsDefault);
                if (byKind != null) decision = new DeliveryDecision { Mode = byKind.Mode, Reason = "Your choice for " + known.Name + "." };
                else if (byTier != null) decision = new DeliveryDecision { Mode = byTier.Mode, Reason = "Your choice for the " + known.Tier + " tier." };
                else decision = new DeliveryDecision { Mode = DefaultFor(known.Tier), Reason = "The default for the " + known.Tier + " tier." };
            }

            decision.Push = decision.Mode == DeliveryModeEnum.PushNow;
            if (decision.Push && preferences.QuietHours != null && InQuietHours(preferences.QuietHours, nowUtc))
            {
                if (tier == InboxTierEnum.Decision && preferences.QuietHours.FirstTierBreaks) decision.Reason += " Quiet hours, which you let this tier break.";
                else
                {
                    decision.Push = false;
                    decision.Reason += " Held: quiet hours.";
                }
            }

            return decision;
        }

        /// <summary>
        /// Whether a time falls in quiet hours. A start after the end spans midnight.
        /// </summary>
        /// <param name="quiet">Quiet hours.</param>
        /// <param name="nowUtc">Now, UTC.</param>
        /// <returns>True inside them.</returns>
        /// <exception cref="ArgumentNullException">Thrown when quiet is null.</exception>
        public static bool InQuietHours(QuietHours quiet, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(quiet);
            TimeZoneInfo zone;
            int start;
            int end;
            try
            {
                zone = ZoneOf(quiet.TimeZone);
                start = MinutesOf(quiet.Start, "Start");
                end = MinutesOf(quiet.End, "End");
            }
            catch (ArgumentException)
            {
                return false;
            }

            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), zone);
            int minute = local.Hour * 60 + local.Minute;
            if (start == end) return false;
            return start < end ? minute >= start && minute < end : minute >= start || minute < end;
        }

        #endregion

        #region Private-Methods

        private static TimeZoneInfo ZoneOf(string? id)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentException("QuietHours.TimeZone is required, an IANA name such as Europe/Paris.");
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id.Trim());
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException || ex is InvalidTimeZoneException)
            {
                throw new ArgumentException("Unknown time zone " + id + ".");
            }
        }

        private static int MinutesOf(string? value, string field)
        {
            if (value == null || !TimeSpan.TryParseExact(value.Trim(), "hh\\:mm", CultureInfo.InvariantCulture, out TimeSpan time) || time.TotalMinutes >= 1440)
                throw new ArgumentException("QuietHours." + field + " must be a time as HH:mm.");
            return (int)time.TotalMinutes;
        }

        #endregion
    }
}
