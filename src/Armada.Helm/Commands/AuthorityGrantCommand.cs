namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Organization;

    /// <summary>
    /// Grant an employee authority, or say what it could do with it.
    /// </summary>
    [Description("Let an employee do something without asking")]
    public class AuthorityGrantCommand : EmployeeCommandBase<AuthorityGrantSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, AuthorityGrantSettings settings, CancellationToken cancellationToken)
        {
            if (!Enum.TryParse(settings.Kind.Trim().Replace("-", "", StringComparison.Ordinal), true, out AuthorityKindEnum kind) || !Enum.IsDefined(kind))
                throw new ArgumentException("Unknown kind " + settings.Kind + ". Use one of: " + String.Join(", ", Enum.GetNames<AuthorityKindEnum>()) + ".");
            if (settings.Days.HasValue && settings.Days.Value < 1) throw new ArgumentException("--days must be 1 or more.");
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null) return 1;
            AuthorityGrantRequest request = new AuthorityGrantRequest
            {
                Kind = kind,
                Scopes = await ReadScopesAsync(settings.Scopes ?? Array.Empty<string>()).ConfigureAwait(false),
                Delegable = settings.Delegable,
                ParallelLimit = settings.Parallel,
                HeadcountLimit = settings.Headcount,
                DepthLimit = settings.Depth,
                RetuneLimit = settings.Retunes,
                RetunePeriodHours = settings.RetuneHours,
                TrialRequired = settings.TrialRequired,
                AfterUntrusted = settings.AfterUntrusted,
                RatePerHour = settings.Rate,
                ExpiresUtc = settings.Days.HasValue ? DateTime.UtcNow.AddDays(settings.Days.Value) : null,
                Reason = settings.Reason
            };
            bool json = IsJsonMode(settings);
            if (settings.DryRun)
            {
                AuthorityPreview? preview = await PostAsync<AuthorityPreview>(PathOf(employee) + "/authority/preview", new AuthorityPreviewRequest { Drafts = new List<AuthorityGrantRequest> { request } }).ConfigureAwait(false);
                if (preview == null) return 1;
                if (json) WriteResponseJson(preview);
                else
                {
                    AnsiConsole.MarkupLine("With this, [bold]" + Markup.Escape(employee.Name) + "[/] could do the following. Nothing was changed.");
                    AuthorityRendering.Write(preview);
                }

                return 0;
            }

            AuthorityItem? granted = await PostAsync<AuthorityItem>(PathOf(employee) + "/authority", request).ConfigureAwait(false);
            if (granted == null) return 1;
            if (json) WriteResponseJson(granted);
            else AnsiConsole.MarkupLine("[green]Given.[/] [bold]" + Markup.Escape(employee.Name) + "[/] may now, without asking: " + Markup.Escape(PermissionText.Name(granted.Kind).ToLowerInvariant()) + " [dim](" + Markup.Escape(granted.Id) + ")[/]. Take it back with: armada authority revoke " + Markup.Escape(employee.Id) + " " + Markup.Escape(granted.Id));
            return 0;
        }

        private async Task<List<AuthorityScope>> ReadScopesAsync(string[] texts)
        {
            List<AuthorityScope> scopes = new List<AuthorityScope>();
            foreach (string text in texts)
            {
                int at = text.IndexOf('=', StringComparison.Ordinal);
                string value = at < 0 ? "" : text.Substring(at + 1).Trim();
                if (value.Length == 0 || !Enum.TryParse(text.Substring(0, at).Trim(), true, out AuthorityScopeKindEnum kind) || !Enum.IsDefined(kind))
                    throw new ArgumentException("--scope is Kind=value, and Kind is one of: " + String.Join(", ", Enum.GetNames<AuthorityScopeKindEnum>()) + ". Got: " + text);
                scopes.Add(new AuthorityScope(kind, value == AuthorityScope.Any ? value : await ReadValueAsync(kind, value).ConfigureAwait(false)));
            }

            return scopes;
        }

        private async Task<string> ReadValueAsync(AuthorityScopeKindEnum kind, string value)
        {
            string? id;
            switch (kind)
            {
                case AuthorityScopeKindEnum.Vessel: id = EntityResolver.ResolveVessel((await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false)).Objects, value)?.Id; break;
                case AuthorityScopeKindEnum.Fleet: id = EntityResolver.ResolveFleet((await GetAllAsync<Fleet>("/api/v1/fleets").ConfigureAwait(false)).Objects, value)?.Id; break;
                case AuthorityScopeKindEnum.Captain: id = EntityResolver.ResolveCaptain((await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false)).Objects, value)?.Id; break;
                case AuthorityScopeKindEnum.Subtree: id = (await ReadEmployeeAsync(value).ConfigureAwait(false))?.Id; break;
                default: return value;
            }

            return id ?? throw new ArgumentException(kind + " not found: " + value + ".");
        }
    }
}
