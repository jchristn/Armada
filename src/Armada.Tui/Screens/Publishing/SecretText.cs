namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What the Vault screens say about where a secret is, when it ends, and who may use it. No text here holds a value.
    /// </summary>
    public static class SecretText
    {
        #region Public-Methods

        /// <summary>
        /// Where the value is, in a few words.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="secret">Secret.</param>
        /// <param name="harbors">Names of the Harbors by id.</param>
        /// <returns>Display text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Where(ITextLocalizer loc, Secret secret, IReadOnlyDictionary<string, string> harbors)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(secret);
            ArgumentNullException.ThrowIfNull(harbors);
            string host = Host(loc, secret.HarborId, harbors);
            switch (secret.Location)
            {
                case Secret.LocationAdmiral:
                case Secret.LocationHarbor: return host;
                case Secret.LocationHost: return host + ", " + loc.T(Provider(secret.Provider));
                default: return loc.T(Provider(secret.Provider));
            }
        }

        /// <summary>
        /// The name of a host.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="harborId">Harbor, or null for the Admiral.</param>
        /// <param name="harbors">Names of the Harbors by id.</param>
        /// <returns>Display text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Host(ITextLocalizer loc, string? harborId, IReadOnlyDictionary<string, string> harbors)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(harbors);
            if (String.IsNullOrEmpty(harborId)) return loc.T("The Admiral");
            return harbors.TryGetValue(harborId, out string? name) ? name : harborId;
        }

        /// <summary>
        /// What keeps a value.
        /// </summary>
        /// <param name="provider">Provider.</param>
        /// <returns>English catalog text.</returns>
        public static string Provider(SecretProviderEnum provider)
        {
            switch (provider)
            {
                case SecretProviderEnum.EnvironmentVariable: return "Variable of the host";
                case SecretProviderEnum.FilePath: return "File on the host";
                case SecretProviderEnum.AwsSecretsManager: return "AWS Secrets Manager";
                case SecretProviderEnum.AzureKeyVaultSecret: return "Azure Key Vault";
                case SecretProviderEnum.HashiCorpVault: return "HashiCorp Vault";
                case SecretProviderEnum.OnePassword: return "1Password";
                case SecretProviderEnum.LeaseCommand: return "Leased by a command";
                case SecretProviderEnum.LeaseTokenExchange: return "Leased by a token exchange";
                default: return "Kept by Armada, encrypted";
            }
        }

        /// <summary>
        /// When a value ends, in a few words.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="secret">Secret.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="severity">Severity it is drawn with.</param>
        /// <returns>Display text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Ends(ITextLocalizer loc, Secret secret, DateTime nowUtc, out StatusSeverityEnum severity)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(secret);
            severity = StatusSeverityEnum.Info;
            if (!secret.ExpiresUtc.HasValue) return "-";
            if (secret.ExpiryStage == SecretExpiryStageEnum.Expired || secret.ExpiresUtc.Value <= nowUtc)
            {
                severity = StatusSeverityEnum.Error;
                return loc.T("Expired");
            }

            if (secret.ExpiryStage != SecretExpiryStageEnum.None) severity = secret.ExpiryStage == SecretExpiryStageEnum.Urgent ? StatusSeverityEnum.Error : StatusSeverityEnum.Warning;
            return Until(loc, secret.ExpiresUtc.Value, nowUtc);
        }

        /// <summary>
        /// How long it is until a moment.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="utc">Moment.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>Display text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Until(ITextLocalizer loc, DateTime utc, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(loc);
            TimeSpan left = utc - nowUtc;
            if (left.TotalHours < 48) return loc.T("in {{count}} h", LocalizationArgs.Of("count", loc.FormatNumber(Math.Max(1, (long)left.TotalHours))));
            return loc.T("in {{count}} days", LocalizationArgs.Of("count", loc.FormatNumber((long)Math.Round(left.TotalDays))));
        }

        /// <summary>
        /// How a run gets the value.
        /// </summary>
        /// <param name="mode">Way of delivery.</param>
        /// <returns>English catalog text.</returns>
        public static string Delivery(SecretDeliveryModeEnum mode)
        {
            switch (mode)
            {
                case SecretDeliveryModeEnum.File: return "As a file";
                case SecretDeliveryModeEnum.Brokered: return "Armada uses it for the run";
                default: return "As a variable";
            }
        }

        /// <summary>
        /// Who a grant is for.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="grant">Grant.</param>
        /// <returns>Display text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Grantee(ITextLocalizer loc, SecretGrant grant)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(grant);
            string name = grant.GranteeName ?? grant.EmployeeId ?? grant.WorkflowProfileId ?? "-";
            return grant.GranteeKind == SecretGranteeKindEnum.WorkflowProfile ? name + " (" + loc.T("Workflow profile") + ")" : grant.GranteeKind == SecretGranteeKindEnum.ToolServer ? name + " (" + loc.T("Tool server") + ")" : name;
        }

        /// <summary>
        /// Where a grant applies: vessels, registries and duties by name.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="scopes">Scopes.</param>
        /// <param name="vessels">Names of the vessels by id.</param>
        /// <param name="registries">Names of the registries by id.</param>
        /// <returns>Display text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Scopes(ITextLocalizer loc, IEnumerable<SecretGrantScope> scopes, IReadOnlyDictionary<string, string> vessels, IReadOnlyDictionary<string, string> registries)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(scopes);
            ArgumentNullException.ThrowIfNull(vessels);
            ArgumentNullException.ThrowIfNull(registries);
            List<SecretGrantScope> all = scopes.ToList();
            List<string> parts = new List<string>();
            List<string> named = all.Where(s => s.Kind == SecretGrantScopeKindEnum.Vessel).Select(s => s.Value == SecretGrantScope.Any ? loc.T("Every vessel") : vessels.TryGetValue(s.Value, out string? name) ? name : s.Value).ToList();
            if (named.Count > 0) parts.Add(String.Join(", ", named));
            named = all.Where(s => s.Kind == SecretGrantScopeKindEnum.Registry).Select(s => registries.TryGetValue(s.Value, out string? name) ? name : s.Value).ToList();
            if (named.Count > 0) parts.Add(loc.T("to publish at {{registries}}", LocalizationArgs.Of("registries", String.Join(", ", named))));
            named = all.Where(s => s.Kind == SecretGrantScopeKindEnum.Duty).Select(s => EnumWords.Say(loc, s.Value)).ToList();
            if (named.Count > 0) parts.Add(loc.T("only while it does: {{duties}}", LocalizationArgs.Of("duties", String.Join(", ", named))));
            return parts.Count == 0 ? "-" : String.Join("; ", parts);
        }

        /// <summary>
        /// How a grant stands.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>English catalog text.</returns>
        public static string State(SecretGrantStateEnum state)
        {
            switch (state)
            {
                case SecretGrantStateEnum.Expired: return "Expired";
                case SecretGrantStateEnum.Revoked: return "Taken back";
                case SecretGrantStateEnum.Ended: return "Ended";
                default: return "In force";
            }
        }

        /// <summary>
        /// How well the value is kept apart: what it protects against, why, and what would help.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="containment">Statement, or null when nothing is known.</param>
        /// <returns>Display text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Containment(ITextLocalizer loc, ContainmentStatement? containment)
        {
            ArgumentNullException.ThrowIfNull(loc);
            if (containment == null) return loc.T("Armada does not know how well this host keeps runs apart.");
            List<string> parts = new List<string>
            {
                ServerWords.Say(loc, containment.ProtectsKey, null, containment.Protects),
                ServerWords.Say(loc, containment.ReasonKey, containment.ReasonParams, containment.Reason)
            };
            if (!String.IsNullOrEmpty(containment.Recommendation)) parts.Add(ServerWords.Say(loc, containment.RecommendationKey, null, containment.Recommendation));
            return String.Join(" ", parts.Where(p => !String.IsNullOrEmpty(p)));
        }

        /// <summary>
        /// Read a number of days that a person typed.
        /// </summary>
        /// <param name="text">Text; empty is no end.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="expiresUtc">When it ends, or null for never.</param>
        /// <returns>False when the text is no whole number of 1 to 3650 days.</returns>
        public static bool TryDays(string? text, DateTime nowUtc, out DateTime? expiresUtc)
        {
            expiresUtc = null;
            if (String.IsNullOrWhiteSpace(text)) return true;
            if (!Int32.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int days) || days < 1 || days > 3650) return false;
            expiresUtc = nowUtc.AddDays(days);
            return true;
        }

        #endregion
    }
}
