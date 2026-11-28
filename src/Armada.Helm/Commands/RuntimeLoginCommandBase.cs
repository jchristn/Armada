namespace Armada.Helm.Commands
{
    using System;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Shared plumbing for the <c>armada runtime-login</c> commands: resolve a login by ID or name and print why when
    /// none matches.
    /// </summary>
    /// <typeparam name="TSettings">Settings type.</typeparam>
    public abstract class RuntimeLoginCommandBase<TSettings> : BaseCommand<TSettings> where TSettings : CommandSettings
    {
        #region Protected-Methods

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
