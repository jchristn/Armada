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
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.ChatSetup;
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
            if (kind == AuthorityKindEnum.UseChat && (settings.Scopes == null || settings.Scopes.Length == 0))
                throw new ArgumentException("Say in which channel: --scope \"Channel=#builds\", or --scope Channel=acme for every linked channel of the connection acme. armada chat link list shows them.");
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null) return 1;
            AuthorityGrantRequest request = new AuthorityGrantRequest
            {
                Kind = kind,
                Scopes = await ReadScopesAsync(kind, settings.Scopes ?? Array.Empty<string>()).ConfigureAwait(false),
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
            else if (granted.Kind == AuthorityKindEnum.UseChat) await WriteChatAsync(employee, granted).ConfigureAwait(false);
            else AnsiConsole.MarkupLine("[green]Given.[/] [bold]" + Markup.Escape(employee.Name) + "[/] may now, without asking: " + Markup.Escape(PermissionText.Name(granted.Kind).ToLowerInvariant()) + " [dim](" + Markup.Escape(granted.Id) + ")[/]. Take it back with: armada authority revoke " + Markup.Escape(employee.Id) + " " + Markup.Escape(granted.Id));
            return 0;
        }

        private async Task<List<AuthorityScope>> ReadScopesAsync(AuthorityKindEnum granted, string[] texts)
        {
            List<AuthorityScope> scopes = new List<AuthorityScope>();
            foreach (string text in texts)
            {
                int at = text.IndexOf('=', StringComparison.Ordinal);
                string value = at < 0 ? "" : text.Substring(at + 1).Trim();
                if (value.Length == 0 || !Enum.TryParse(text.Substring(0, at).Trim(), true, out AuthorityScopeKindEnum kind) || !Enum.IsDefined(kind))
                    throw new ArgumentException("--scope is Kind=value, and Kind is one of: " + String.Join(", ", Enum.GetNames<AuthorityScopeKindEnum>()) + ". Got: " + text);
                scopes.Add(new AuthorityScope(kind, value == AuthorityScope.Any ? value : await ReadValueAsync(granted, kind, value).ConfigureAwait(false)));
            }

            return scopes;
        }

        private async Task WriteChatAsync(Employee employee, AuthorityItem granted)
        {
            EntityNames names = await ReadNamesAsync(granted.Scopes.Select(s => (string?)s.Value)).ConfigureAwait(false);
            AnsiConsole.MarkupLine("[green]Given.[/] [bold]" + Markup.Escape(employee.Name) + "[/] may now write first, without asking, in " + Markup.Escape(PermissionText.Scopes(OrganizationWords.English, granted.Scopes, names.ById).Replace("Every linked", "every linked", StringComparison.Ordinal)) + ": "
                + (granted.RatePerHour.HasValue ? "at most " + granted.RatePerHour.Value + (granted.RatePerHour.Value == 1 ? " post" : " posts") + " an hour in each channel" : "as often as the limits of a channel allow") + ".");
            List<ChatLink> links = await EnumerateAllAsync<ChatLink>("/api/v1/chat/links/enumerate").ConfigureAwait(false) ?? new List<ChatLink>();
            List<string> outside = links.Where(l => l.HasOutsidePeople && granted.Scopes.Any(s => s.Value == l.Id || s.Value == l.ConnectionId || s.Value == AuthorityScope.Any)).Select(l => ChatWords.Channel(OrganizationWords.English, l.ChannelId, l.ChannelName)).ToList();
            if (outside.Count > 0) AnsiConsole.MarkupLine("[gold1]People from outside read " + Markup.Escape(String.Join(", ", outside)) + ". There it still asks, until you also give it PostOutward for the channel.[/]");
            AnsiConsole.MarkupLine("Take it back with: armada authority revoke " + Markup.Escape(employee.Id) + " " + Markup.Escape(granted.Id));
        }

        // A linked channel by name, a whole connection by name, or an id. What is none of these can still be a place on GitHub.
        private async Task<string> ReadChannelAsync(AuthorityKindEnum granted, string value)
        {
            string key = value.TrimStart('#');
            if (key.StartsWith(Constants.ChatLinkIdPrefix, StringComparison.Ordinal) || key.StartsWith(Constants.ChatConnectionIdPrefix, StringComparison.Ordinal)) return key;
            List<ChatLink> links = (await EnumerateAllAsync<ChatLink>("/api/v1/chat/links/enumerate").ConfigureAwait(false) ?? new List<ChatLink>())
                .Where(l => l.ChannelId != ChatLink.Direct && (l.ChannelId == key || String.Equals(l.ChannelName?.TrimStart('#'), key, StringComparison.OrdinalIgnoreCase))).ToList();
            if (links.Count > 1) throw new ArgumentException("Several linked channels are called " + value + ". Use the ID of one: " + String.Join(", ", links.Select(l => l.Id)) + ".");
            if (links.Count == 1) return links[0].Id;
            ChatConnection? connection = value.StartsWith('#') ? null : (await EnumerateAllAsync<ChatConnection>("/api/v1/chat/connections/enumerate").ConfigureAwait(false) ?? new List<ChatConnection>()).FirstOrDefault(c => String.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase));
            if (connection != null) return connection.Id;
            if (granted != AuthorityKindEnum.UseChat && !value.StartsWith('#')) return value;
            throw new ArgumentException("No linked channel or connection is called " + value + ". See them with: armada chat link list");
        }

        private async Task<string> ReadValueAsync(AuthorityKindEnum granted, AuthorityScopeKindEnum kind, string value)
        {
            string? id;
            switch (kind)
            {
                case AuthorityScopeKindEnum.Vessel: id = EntityResolver.ResolveVessel((await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false)).Objects, value)?.Id; break;
                case AuthorityScopeKindEnum.Fleet: id = EntityResolver.ResolveFleet((await GetAllAsync<Fleet>("/api/v1/fleets").ConfigureAwait(false)).Objects, value)?.Id; break;
                case AuthorityScopeKindEnum.Captain: id = EntityResolver.ResolveCaptain((await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false)).Objects, value)?.Id; break;
                case AuthorityScopeKindEnum.Subtree: id = (await ReadEmployeeAsync(value).ConfigureAwait(false))?.Id; break;
                case AuthorityScopeKindEnum.Channel: return await ReadChannelAsync(granted, value).ConfigureAwait(false);
                default: return value;
            }

            return id ?? throw new ArgumentException(kind + " not found: " + value + ".");
        }
    }
}
