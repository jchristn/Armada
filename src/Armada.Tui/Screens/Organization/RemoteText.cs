namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// A remote employee and the agent behind it, in words. Thread-safe (stateless).
    /// </summary>
    public static class RemoteText
    {
        #region Public-Members

        /// <summary>
        /// Most changed lines of an Agent Card a confirmation shows; the employee's page shows them all.
        /// </summary>
        public const int MaxChanges = 8;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the agent takes work, in English.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Label.</returns>
        public static string State(RemoteAgentStateEnum state)
        {
            switch (state)
            {
                case RemoteAgentStateEnum.Draft: return "Waiting to be accepted";
                case RemoteAgentStateEnum.CardChanged: return "Card changed";
                case RemoteAgentStateEnum.Unavailable: return "Unavailable";
                default: return "Available";
            }
        }

        /// <summary>
        /// What is known of who wrote a card, in English.
        /// </summary>
        /// <param name="signed">Whether the card is signed.</param>
        /// <param name="verified">Whether the signature verified.</param>
        /// <returns>Sentence.</returns>
        public static string Signature(bool signed, bool verified)
        {
            if (verified) return "Signed, and the signature is verified.";
            return signed ? "Signed, but the signature is not verified." : "Not signed, so nothing proves who wrote it.";
        }

        /// <summary>
        /// What adding a remote employee does, for the confirmation: where Armada connects, what leaves, and who may use it.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="request">Request.</param>
        /// <param name="secretName">Name of the credential's secret, or null when none is sent.</param>
        /// <param name="managerName">Name of its manager, or null.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> or <paramref name="request"/> is null.</exception>
        public static string Add(ITextLocalizer loc, RemoteEmployeeRequest request, string? secretName, string? managerName)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(request);
            string endpoint = request.Endpoint ?? "";
            List<string> lines = new List<string>();
            lines.Add(request.Protocol == RemoteProtocolEnum.A2A
                ? loc.T("Armada connects to {{address}} now and reads the agent's card. A card with a bad signature is refused.", LocalizationArgs.Of("address", endpoint))
                : loc.T("Armada calls the tool {{tool}} at {{address}} each time it gets work.", LocalizationArgs.Of("tool", request.McpTool, "address", endpoint)));
            lines.Add("");
            lines.AddRange(Leaves(loc, endpoint, secretName));
            lines.Add(loc.T("Who can give it work: you and other people here. An employee, its manager included, needs a permission first."));
            lines.Add(loc.T("Reports to") + ": " + (managerName ?? loc.T("No manager (top of the tree)")));
            lines.Add(loc.T("Duties") + ": " + DutyText.Names(request.Duties ?? new List<DutyEnum>(), loc.T));
            return String.Join("\n", lines);
        }

        /// <summary>
        /// What leaves this Admiral when the agent gets work.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="endpoint">Address of the agent.</param>
        /// <param name="secretName">Name of the credential's secret, or null.</param>
        /// <returns>Lines.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> or <paramref name="endpoint"/> is null.</exception>
        public static List<string> Leaves(ITextLocalizer loc, string endpoint, string? secretName)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(endpoint);
            List<string> lines = new List<string>();
            lines.Add(secretName == null
                ? loc.T("What leaves this Admiral: the text of the work it gets. No secret is sent.")
                : loc.T("What leaves this Admiral: the text of the work it gets, and the secret {{secret}} as its credential. No other secret is sent.", LocalizationArgs.Of("secret", secretName)));
            if (endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) lines.Add(loc.T("The address is http, not https: others on the network can read what is sent."));
            return lines;
        }

        /// <summary>
        /// What accepting a changed card changes, for the confirmation.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="remote">Remote employee with a card that waits.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Accept(ITextLocalizer loc, RemoteEmployee remote)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(remote);
            List<string> lines = new List<string>();
            lines.Add(loc.T("The new card: {{signature}}", LocalizationArgs.Of("signature", loc.T(remote.Agent.PendingCardVerified ? Signature(true, true) : Signature(false, false)))));
            lines.Add(loc.T("What changed") + ":");
            lines.AddRange(remote.CardChanges.Take(MaxChanges).Select(c => "- " + c));
            int more = remote.CardChanges.Count - MaxChanges;
            if (more > 0) lines.Add(loc.T("And {{count}} more, on the employee's page.", LocalizationArgs.Of("count", more)));
            lines.Add("");
            lines.Add(loc.T("{{name}} takes work again once you accept.", LocalizationArgs.Of("name", remote.Employee.Name)));
            return String.Join("\n", lines);
        }

        #endregion
    }
}
