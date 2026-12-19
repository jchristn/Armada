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
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Sign a person in and keep their session in the profile store.
    /// </summary>
    [Description("Sign in to the Admiral and keep the session for later commands")]
    public class LoginCommand : BaseCommand<LoginSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, LoginSettings settings, CancellationToken cancellationToken)
        {
            AdmiralTarget target = GetTarget();
            HelmSessions.RequireKey(target);
            if (!HelmSecretInput.CanPrompt())
            {
                Console.Error.WriteLine("Error: armada login asks for a password on the terminal. A script uses a personal token: set " + AdmiralTargetResolver.TokenEnvironmentVariable + " or pass --token.");
                return 1;
            }

            await EnsureServerAsync().ConfigureAwait(false);
            ArmadaClientOptions options = new ArmadaClientOptions(target.BaseUrl) { UserAgent = "Armada.Helm" };
            using (ArmadaClient client = new ArmadaClient(options))
            {
                AuthenticateRequest? request = settings.Code ? AskCode() : await AskPasswordAsync(client, settings, cancellationToken).ConfigureAwait(false);
                if (request == null) return 1;
                request.Client = CredentialClientEnum.Cli;
                AuthenticateResult? result;
                try
                {
                    result = await client.Auth.AuthenticateAsync(request, cancellationToken).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex) when (ex.StatusCode == 401)
                {
                    result = null;
                }
                catch (ArmadaApiException ex)
                {
                    Console.Error.WriteLine("Error: " + (ex.StatusCode == 403 ? "this account cannot sign in: its tenant is not active." : ex.Message));
                    return 1;
                }

                if (result == null || !result.Success || String.IsNullOrEmpty(result.Token))
                {
                    Console.Error.WriteLine(settings.Code ? "Error: the code is not accepted. It works once and the Admiral prints a new one at each start." : "Error: the email or password is not right. Check both and try again. If you forgot the password, an administrator can set a new one for you.");
                    string? notice = target.IsLocal ? FirstSignInNotice.Read(GetSettings().DataDirectory) : null;
                    if (notice != null) Console.Error.WriteLine(notice);
                    return 1;
                }

                options.Token = result.Token;
                if (result.PasswordChangeRequired && !await SetPasswordAsync(client, null, cancellationToken).ConfigureAwait(false))
                {
                    await client.Auth.SignOutAsync(cancellationToken).ConfigureAwait(false);
                    return 1;
                }

                if (result.GeneratedPassword && !IsJsonMode(settings)) await SetPasswordAsync(client, request.Password, cancellationToken).ConfigureAwait(false);
                string store = await HelmSessions.SaveAsync(target, result.Token!, cancellationToken).ConfigureAwait(false);
                WhoAmIResult? me = await client.Auth.WhoamiAsync(cancellationToken).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteResponseJson(new SignInResult { Admiral = target.BaseUrl, SignedIn = true, Email = me?.User?.Email ?? request.Email, Store = store });
                    return 0;
                }

                AnsiConsole.MarkupLine("[green]Signed in[/] to " + Markup.Escape(target.Describe()) + " as [bold]" + Markup.Escape(me?.User?.Email ?? request.Email ?? "") + "[/] [dim](session kept in " + Markup.Escape(store) + ")[/]");
                if (target.IsLocal) await WarnAboutCaptainsAsync(client, cancellationToken).ConfigureAwait(false);
                await ShowWhatChangedAsync(client, target, cancellationToken).ConfigureAwait(false);
                return 0;
            }
        }

        private static AuthenticateRequest? AskCode()
        {
            string? code = HelmSecretInput.Read("One-time code:");
            return code == null ? null : new AuthenticateRequest { Code = code };
        }

        private static async Task<AuthenticateRequest?> AskPasswordAsync(ArmadaClient client, LoginSettings settings, CancellationToken token)
        {
            string email = String.IsNullOrWhiteSpace(settings.Email)
                ? AnsiConsole.Prompt(new TextPrompt<string>("Email:").DefaultValue(Constants.DefaultUserEmail))
                : settings.Email;
            email = email.Trim();
            string? tenant = String.IsNullOrWhiteSpace(settings.Tenant) ? null : settings.Tenant.Trim();
            if (tenant == null)
            {
                TenantLookupResult? found = await client.Auth.LookupTenantsAsync(email, new PagedQuery { MaxResults = 100 }, token).ConfigureAwait(false);
                List<TenantListEntry> tenants = found?.Tenants ?? new List<TenantListEntry>();
                if (tenants.Count > 1)
                    tenant = AnsiConsole.Prompt(new SelectionPrompt<TenantListEntry>().Title("Tenant:").UseConverter(entry => Markup.Escape(entry.Name + " (" + entry.Id + ")")).AddChoices(tenants)).Id;
                else
                    tenant = tenants.FirstOrDefault()?.Id ?? Constants.DefaultTenantId;
            }

            string? password = HelmSecretInput.Read("Password:");
            return password == null ? null : new AuthenticateRequest { Email = email, TenantId = tenant, Password = password };
        }

        private static async Task<bool> SetPasswordAsync(ArmadaClient client, string? current, CancellationToken token)
        {
            AnsiConsole.MarkupLine(current == null
                ? "This account has no password yet. Choose one, at least " + PasswordChangeRequest.MinimumLength + " characters."
                : "You signed in with a password that Armada made. It is stored nowhere any more. Choose your own, at least " + PasswordChangeRequest.MinimumLength + " characters, or press Enter to keep it.");
            for (int attempt = 0; attempt < 3; attempt++)
            {
                string? first = HelmSecretInput.Read("New password:");
                if (current != null && String.IsNullOrEmpty(first)) return true;
                string? second = first == null ? null : HelmSecretInput.Read("Again:");
                if (first == null || second == null) return false;
                if (!String.Equals(first, second, StringComparison.Ordinal))
                {
                    AnsiConsole.MarkupLine("[red]The two are not the same.[/]");
                    continue;
                }

                try
                {
                    await client.Auth.ChangePasswordAsync(new PasswordChangeRequest { CurrentPassword = current, NewPassword = first }, token).ConfigureAwait(false);
                    return true;
                }
                catch (ArmadaApiException ex)
                {
                    AnsiConsole.MarkupLine("[red]" + Markup.Escape(ex.Message) + "[/]");
                }
            }

            return false;
        }

        private static async Task ShowWhatChangedAsync(ArmadaClient client, AdmiralTarget target, CancellationToken token)
        {
            foreach (string line in await WhatChangedNotice.ReadAsync(client, target.BaseUrl, token).ConfigureAwait(false))
                AnsiConsole.MarkupLine("[gold1]" + Markup.Escape(line) + "[/]");
        }

        /// <summary>
        /// At the Shared account level a captain can read what this account can read, the stored session included.
        /// </summary>
        private static async Task WarnAboutCaptainsAsync(ArmadaClient client, CancellationToken token)
        {
            try
            {
                EnumerationResult<Captain>? captains = await client.Captains.ListAsync(null, token).ConfigureAwait(false);
                if (captains == null || captains.TotalRecords < 1) return;
                AnsiConsole.MarkupLine("[gold1]Note:[/] captains run on this machine, and by default under this OS account. Such a captain can read the stored session. It cannot elevate it: acts that need your password still do. Run captains in another account or a container to close this.");
            }
            catch (ArmadaApiException)
            {
                // The note is advice; signing in worked.
            }
        }
    }
}
