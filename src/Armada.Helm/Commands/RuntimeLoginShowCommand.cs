namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Show one runtime login with its latest usage and bound captains.
    /// </summary>
    [Description("Show a runtime login, its usage and its captains")]
    public class RuntimeLoginShowCommand : RuntimeLoginCommandBase<RuntimeLoginIdSettings>
    {
        /// <inheritdoc />
        protected override async Task<int> RunAsync(CommandContext context, RuntimeLoginIdSettings settings, CancellationToken cancellationToken)
        {
            RuntimeLogin? login = await RequireLoginAsync(settings.Login).ConfigureAwait(false);
            if (login == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(login);
                return 0;
            }

            RuntimeLoginUsage? usage = null;
            EnumerationResult<Captain>? captains = null;
            try
            {
                usage = await GetAsync<RuntimeLoginUsage>(LoginPath(login.Id) + "/usage").ConfigureAwait(false);
            }
            catch (System.Net.Http.HttpRequestException)
            {
                // Usage is optional detail; the login itself was read.
            }

            try
            {
                captains = await GetAsync<EnumerationResult<Captain>>(LoginPath(login.Id) + "/captains?maxResults=100").ConfigureAwait(false);
            }
            catch (System.Net.Http.HttpRequestException)
            {
            }

            Dictionary<string, string> harborNames = await HarborNamesAsync(new[] { login }).ConfigureAwait(false);
            RuntimeLoginRendering.WriteDetail(login, usage, captains, harborNames);
            return 0;
        }
    }
}
