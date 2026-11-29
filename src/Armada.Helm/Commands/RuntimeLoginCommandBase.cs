namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Shared plumbing for the <c>armada runtime-login</c> commands: resolve a login by ID or name and print why when
    /// none matches, ask for confirmation only on a terminal, and exit with <see cref="RuntimeLoginExitCodes"/>: a
    /// request the Admiral refused prints its message and exits <see cref="RuntimeLoginExitCodes.Failed"/>, the same as a
    /// login that is not found.
    /// </summary>
    /// <typeparam name="TSettings">Settings type.</typeparam>
    public abstract class RuntimeLoginCommandBase<TSettings> : BaseCommand<TSettings> where TSettings : CommandSettings
    {
        #region Public-Methods

        /// <inheritdoc />
        public sealed override async Task<int> ExecuteAsync(CommandContext context, TSettings settings, CancellationToken cancellationToken)
        {
            try
            {
                return await RunAsync(context, settings, cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException ex) when (ex.StatusCode.HasValue && ex.StatusCode != HttpStatusCode.Unauthorized && ex.StatusCode != HttpStatusCode.Forbidden)
            {
                HelmConsole.Error.MarkupLine("[red]Error:[/] " + Markup.Escape(ex.Message));
                return RuntimeLoginExitCodes.Failed;
            }
        }

        #endregion

        #region Protected-Methods

        /// <summary>
        /// Run the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A <see cref="RuntimeLoginExitCodes"/> value.</returns>
        protected abstract Task<int> RunAsync(CommandContext context, TSettings settings, CancellationToken cancellationToken);

        /// <summary>
        /// Ask a yes/no question on the terminal, or, when there is none to ask on (standard input redirected, or no
        /// interactive console), print that <c>--yes</c> is needed and decline.
        /// </summary>
        /// <param name="question">Question, as Spectre markup.</param>
        /// <param name="action">What the command would do, for the message, for example "remove runtime login work".</param>
        /// <returns>True to go ahead.</returns>
        protected static bool ConfirmOrExplain(string question, string action)
        {
            if (!AnsiConsole.Profile.Capabilities.Interactive || Console.IsInputRedirected)
            {
                HelmConsole.Error.MarkupLine("[red]Not confirmed: there is no terminal to ask whether to " + Markup.Escape(action) + ". Pass --yes (-y) to go ahead without a prompt.[/]");
                return false;
            }

            return AnsiConsole.Confirm(question);
        }

        /// <summary>
        /// The login named by an ID or name, or null after printing why none matched.
        /// </summary>
        /// <param name="idOrName">Login ID or name.</param>
        /// <returns>The login, or null.</returns>
        protected async Task<RuntimeLogin?> RequireLoginAsync(string idOrName)
        {
            RuntimeLoginLookup lookup = await FindRuntimeLoginAsync(idOrName).ConfigureAwait(false);
            if (lookup.Login == null)
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(lookup.Error ?? "Runtime login not found.") + "[/]");
            return lookup.Login;
        }

        /// <summary>
        /// Names of the Harbors the logins live on, by Harbor ID, read once (empty when no login is on a Harbor or the
        /// caller cannot read Harbors; the host then shows the Harbor ID).
        /// </summary>
        /// <param name="logins">Logins being shown.</param>
        /// <returns>Harbor names by ID.</returns>
        protected async Task<Dictionary<string, string>> HarborNamesAsync(IEnumerable<RuntimeLogin> logins)
        {
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
            // The Admiral names the host on every login (HostName); only an older Admiral needs the Harbor list.
            if (logins == null || !logins.Any(l => !String.IsNullOrEmpty(l.HarborId) && String.IsNullOrWhiteSpace(l.HostName))) return names;
            try
            {
                List<Harbor>? harbors = await EnumerateAllAsync<Harbor>("/api/v1/harbors/enumerate").ConfigureAwait(false);
                foreach (Harbor harbor in harbors ?? new List<Harbor>())
                {
                    if (!String.IsNullOrEmpty(harbor.Id) && !String.IsNullOrEmpty(harbor.Name)) names[harbor.Id] = harbor.Name;
                }
            }
            catch (HttpRequestException)
            {
                // Harbor names are optional context.
            }
            catch (AdmiralTargetException)
            {
                // A credential that cannot read Harbors still lists logins.
            }

            return names;
        }

        /// <summary>
        /// The login's route path.
        /// </summary>
        /// <param name="id">Login ID.</param>
        /// <returns>Path.</returns>
        protected static string LoginPath(string id)
        {
            return "/api/v1/runtime-logins/" + Uri.EscapeDataString(id);
        }

        #endregion
    }
}
