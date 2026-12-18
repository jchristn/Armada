namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Show who the CLI acts as.
    /// </summary>
    [Description("Show who you are signed in as")]
    public class WhoamiCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            WhoAmIResult? me = await GetAsync<WhoAmIResult>("/api/v1/whoami").ConfigureAwait(false);
            if (me?.User == null)
            {
                HelmConsole.Error.MarkupLine("[red]The Admiral did not say who you are.[/]");
                return 1;
            }

            if (settings.Json)
            {
                WriteResponseJson(me);
                return 0;
            }

            AdmiralTarget target = GetTarget();
            string role = me.User.IsAdmin ? "global administrator" : me.User.IsTenantAdmin ? "tenant administrator" : "user";
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(me.User.Email) + "[/] (" + role + ") in tenant " + Markup.Escape(me.Tenant?.Name ?? me.User.TenantId));
            AnsiConsole.MarkupLine("[dim]Admiral: " + Markup.Escape(target.Describe()) + "; credential: " + Markup.Escape(target.DescribeCredential()) + "[/]");
            return 0;
        }
    }
}
