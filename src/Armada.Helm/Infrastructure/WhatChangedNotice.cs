namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The first sign-in after an upgrade says so once per person in the CLI, and where the What Changed page is (AG-2.31).
    /// </summary>
    internal static class WhatChangedNotice
    {
        /// <summary>
        /// The lines to print, empty when there is nothing new for this person in the CLI. Once read, they are not shown again.
        /// </summary>
        /// <param name="client">Client with the person's session.</param>
        /// <param name="baseUrl">Address of the Admiral.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Plain text lines.</returns>
        /// <exception cref="ArgumentNullException">Thrown when client or baseUrl is null.</exception>
        internal static async Task<List<string>> ReadAsync(ArmadaClient client, string baseUrl, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            ArgumentNullException.ThrowIfNull(baseUrl);
            List<string> lines = new List<string>();
            try
            {
                UpgradeReportPage? page = await client.Status.GetUpgradeReportAsync(CredentialClientEnum.Cli, token).ConfigureAwait(false);
                if (page?.Report == null || !page.Show) return lines;
                lines.Add("Armada was updated to " + (page.Report.ToProductVersion ?? "a new version") + ". What moved, what replaced auto-approve and what else the update changed is on the What Changed page: "
                    + baseUrl.TrimEnd('/') + "/dashboard/server?tab=what-changed, or under Settings in armada tui.");
                if (page.Harbors.Count == 1) lines.Add("1 Harbor gets no work until it is updated. The page names it.");
                else if (page.Harbors.Count > 1) lines.Add(page.Harbors.Count + " Harbors get no work until they are updated. The page names them.");
                await client.Status.MarkUpgradeReportSeenAsync(CredentialClientEnum.Cli, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                // The notice is advice; signing in worked.
            }

            return lines;
        }
    }
}
