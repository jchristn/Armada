namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Shared parsing for employee commands that replace a list of captain matchers (priorities, tier-up ladder):
    /// parse each spec and resolve <c>captain=</c> and <c>login=</c> names to IDs.
    /// </summary>
    /// <typeparam name="TSettings">Settings type.</typeparam>
    public abstract class EmployeeMatcherCommandBase<TSettings> : EmployeeCommandBase<TSettings> where TSettings : BaseSettings
    {
        #region Protected-Methods

        /// <summary>
        /// Parse matcher specs in order, resolving captain and login names. Prints why and returns null on the first
        /// spec that does not parse or names something that does not exist.
        /// </summary>
        /// <param name="option">Option name for error text, for example --priority.</param>
        /// <param name="specs">Specs.</param>
        /// <returns>The matchers, or null.</returns>
        /// <exception cref="ArgumentNullException">When specs is null.</exception>
        protected async Task<List<EmployeeCaptainPriority>?> ParseMatchersAsync(string option, string[] specs)
        {
            if (specs == null) throw new ArgumentNullException(nameof(specs));
            List<EmployeeCaptainPriority> rows = new List<EmployeeCaptainPriority>();
            List<Captain>? captains = null;
            foreach (string spec in specs)
            {
                if (!EmployeeRungParser.TryParse(spec, out EmployeeCaptainPriority row, out string? error))
                {
                    HelmConsole.Error.MarkupLine($"[red]{Markup.Escape(option)} {Markup.Escape(spec)}: {Markup.Escape(error ?? "invalid")}[/]");
                    return null;
                }

                if (row.CaptainId != null && !row.CaptainId.StartsWith(Constants.CaptainIdPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    if (captains == null)
                    {
                        EnumerationResult<Captain>? page = await GetAsync<EnumerationResult<Captain>>("/api/v1/captains?maxResults=1000").ConfigureAwait(false);
                        captains = page?.Objects ?? new List<Captain>();
                    }

                    string name = row.CaptainId;
                    Captain? captain = captains.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                    if (captain == null)
                    {
                        HelmConsole.Error.MarkupLine($"[red]{Markup.Escape(option)} {Markup.Escape(spec)}: captain not found: {Markup.Escape(name)}[/]");
                        return null;
                    }

                    row.CaptainId = captain.Id;
                }

                if (row.LoginId != null && !row.LoginId.StartsWith(Constants.RuntimeLoginIdPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    RuntimeLoginLookup lookup = await FindRuntimeLoginAsync(row.LoginId).ConfigureAwait(false);
                    if (lookup.Login == null)
                    {
                        HelmConsole.Error.MarkupLine($"[red]{Markup.Escape(option)} {Markup.Escape(spec)}: {Markup.Escape(lookup.Error ?? "login not found")}[/]");
                        return null;
                    }

                    row.LoginId = lookup.Login.Id;
                }

                rows.Add(row);
            }

            return rows;
        }

        #endregion
    }
}
