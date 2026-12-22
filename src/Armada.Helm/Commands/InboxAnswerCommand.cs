namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Answer one item of the inbox, whatever its kind, or several items with the same answer.
    /// </summary>
    [Description("Answer an inbox item with one of its options. An item that changed since armada inbox listed it on this machine is not answered unless --current or --seen says so")]
    public class InboxAnswerCommand : BaseCommand<InboxAnswerSettings>
    {
        private static readonly JsonSerializerOptions _ErrorJson = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, InboxAnswerSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Days.HasValue && settings.Days.Value < 1) throw new ArgumentException("--days must be 1 or more.");
            string wanted = settings.Option.Trim().Replace('-', '_').ToLowerInvariant();
            bool json = IsJsonMode(settings);
            List<string> ids = SplitIds(settings.Id);
            if (ids.Count == 0) throw new ArgumentException("Name the item to answer, as armada inbox lists it.");
            if (settings.Current && settings.Seen.HasValue) throw new ArgumentException("--current and --seen say different things. Use one of them.");
            if (ids.Count > 1) return await AnswerSeveralAsync(ids, wanted, settings, json).ConfigureAwait(false);
            string path = "/api/v1/inbox/" + Uri.EscapeDataString(ids[0]);
            InboxAnswerBasis basis = await BasisAsync(ids[0], settings).ConfigureAwait(false);
            if (basis.Refusal != null)
            {
                bool ask = !json && AnsiConsole.Profile.Capabilities.Interactive && basis.Current != null;
                if (!ask)
                {
                    HelmConsole.Error.MarkupLine("[red]Not answered:[/] " + Markup.Escape(basis.Refusal));
                    return 1;
                }

                AnsiConsole.MarkupLine("[yellow]" + Markup.Escape(basis.Check == InboxListingCheckEnum.Changed ? "This item changed since armada inbox listed it. It reads now:" : "armada inbox has not listed this item on this machine. It reads now:") + "[/]");
                AnsiConsole.MarkupLine(Markup.Escape(basis.Current!.Title));
                if (!String.IsNullOrWhiteSpace(basis.Current.Detail)) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(basis.Current.Detail) + "[/]");
                if (basis.Current.Options.Count > 0) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(InboxCommand.OptionText(basis.Current)) + "[/]");
                if (!await AnsiConsole.ConfirmAsync("Answer it as it reads now?", false, cancellationToken).ConfigureAwait(false)) return 1;
                basis.SeenUtc = basis.Current.WaitingSinceUtc;
            }

            bool confirmed = settings.Yes;
            if (wanted == InboxKindCatalog.ApproveAndAllow && !confirmed)
            {
                InboxItemDetail? detail = await GetAsync<InboxItemDetail>(path).ConfigureAwait(false);
                StandingAllowPreview allow = detail?.Proposal?.StandingAllow ?? throw new ArgumentException("This item cannot be allowed from now on. Its options are: " + String.Join(", ", detail?.Options.Select(o => o.Name) ?? Array.Empty<string>()) + ".");
                string says = allow.EmployeeName + " will not ask again for " + allow.Kind + (allow.Scopes.Count == 0 ? "" : " (" + String.Join(", ", allow.Scopes.Select(s => s.Kind + "=" + s.Value)) + ")") + ". " + allow.KindText;
                if (!String.IsNullOrEmpty(detail.WaitingPeerName)) says += " " + detail.WaitingPeerName + ", an agent from outside, waits for this answer. What you allow here, it can have " + allow.EmployeeName + " do from now on too, and nobody is asked.";
                if (json || !AnsiConsole.Profile.Capabilities.Interactive)
                {
                    HelmConsole.Error.MarkupLine(Markup.Escape(says) + "\n[red]Add --yes to grant this.[/]");
                    return 1;
                }

                AnsiConsole.MarkupLine(Markup.Escape(says));
                confirmed = await AnsiConsole.ConfirmAsync("Grant this?", false, cancellationToken).ConfigureAwait(false);
                if (!confirmed) return 1;
            }

            InboxAnswer? answer = await PostAsync<InboxAnswer>(path + "/answer", Request(wanted, settings, confirmed, basis)).ConfigureAwait(false);
            if (answer == null) return 1;
            if (json) WriteResponseJson(answer);
            else AnsiConsole.MarkupLine("[green]Answered:[/] " + Markup.Escape(answer.Option) + (String.IsNullOrEmpty(answer.Message) ? "" : ". " + Markup.Escape(answer.Message)));
            return 0;
        }

        /// <summary>
        /// The item IDs of the argument: one, or several separated by commas.
        /// </summary>
        /// <param name="text">The argument.</param>
        /// <returns>The IDs, in order, without repeats.</returns>
        internal static List<string> SplitIds(string? text)
        {
            return (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Why an item may not be answered without asking the person, or null when it may: it changed since armada inbox
        /// listed it, or armada inbox never listed it on this machine.
        /// </summary>
        /// <param name="id">The ID.</param>
        /// <param name="check">How it compares with the listing.</param>
        /// <param name="listed">What was listed, or null.</param>
        /// <returns>The refusal, or null.</returns>
        internal static string? Refusal(string id, InboxListingCheckEnum check, InboxListedItem? listed)
        {
            if (check == InboxListingCheckEnum.Changed)
                return id + " changed since armada inbox listed it" + (listed == null ? "" : " (" + listed.ListedUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC)")
                    + ", so your answer may not fit it any more. Nothing was answered. Run armada inbox to read it again, or add --current to answer it as it reads now.";
            if (check == InboxListingCheckEnum.NotListed)
                return "armada inbox has not listed " + id + " on this machine, so armada cannot tell whether it changed since you read it. Nothing was answered. "
                    + "Run armada inbox first, or add --current to answer it as it reads now.";
            return null;
        }

        // What an answer is based on: the asked time the person read, and why it is refused when it cannot be told.
        private async Task<InboxAnswerBasis> BasisAsync(string id, InboxAnswerSettings settings, List<InboxItem>? waiting = null)
        {
            if (settings.Seen.HasValue) return new InboxAnswerBasis { SeenUtc = settings.Seen.Value.ToUniversalTime() };
            waiting ??= await WaitingAsync().ConfigureAwait(false);
            InboxItem? current = waiting.FirstOrDefault(i => InboxListing.IdOf(i) == id || i.Id == id);
            if (current == null)
            {
                string? answered = await AnsweredElsewhereAsync(id).ConfigureAwait(false);
                if (answered != null) return new InboxAnswerBasis { Refusal = answered };
            }

            if (settings.Current) return new InboxAnswerBasis { Current = current, SeenUtc = current?.WaitingSinceUtc };
            InboxListedItem? listed = InboxListing.Find(GetTarget().BaseUrl, current == null ? id : InboxListing.IdOf(current));
            InboxListingCheckEnum check = InboxListing.Compare(listed, current);
            return new InboxAnswerBasis { Current = current, Check = check, SeenUtc = listed?.WaitingSinceUtc ?? current?.WaitingSinceUtc, Refusal = Refusal(id, check, listed) };
        }

        // An item that no longer waits may have been answered on another device. The Admiral says so on a read of the
        // item, before an answer would ask for the password only to be refused.
        private async Task<string?> AnsweredElsewhereAsync(string id)
        {
            await EnsureServerAsync().ConfigureAwait(false);
            using (HttpResponseMessage response = await GetHttpClient().GetAsync(GetBaseUrl() + "/api/v1/inbox/" + Uri.EscapeDataString(id)).ConfigureAwait(false))
            {
                if (response.StatusCode != HttpStatusCode.Conflict) return null;
                Armada.Core.Client.ApiErrorEnvelope? body = null;
                try
                {
                    body = JsonSerializer.Deserialize<Armada.Core.Client.ApiErrorEnvelope>(await response.Content.ReadAsStringAsync().ConfigureAwait(false), _ErrorJson);
                }
                catch (JsonException)
                {
                    body = null;
                }

                string said = String.IsNullOrWhiteSpace(body?.Message) ? "It no longer waits for an answer." : body!.Message!;
                return id + ": " + said + " Nothing was sent.";
            }
        }

        // Every item that waits for the caller, those put aside included.
        private async Task<List<InboxItem>> WaitingAsync()
        {
            List<InboxItem> waiting = await EnumerateAllAsync<InboxItem>("/api/v1/inbox/enumerate").ConfigureAwait(false) ?? new List<InboxItem>();
            List<InboxItem> aside = await EnumerateAllAsync<InboxItem>("/api/v1/inbox/enumerate", new EnumerationQuery { Status = nameof(InboxStatusEnum.Snoozed) }).ConfigureAwait(false) ?? new List<InboxItem>();
            return waiting.Concat(aside).ToList();
        }

        private static InboxAnswerRequest Request(string wanted, InboxAnswerSettings settings, bool confirmed, InboxAnswerBasis basis)
        {
            return new InboxAnswerRequest
            {
                Option = wanted,
                Reason = settings.Reason,
                Choice = settings.Choice,
                SeenUtc = basis.SeenUtc,
                ArgumentsBasis = basis.ArgumentsBasis,
                Confirm = confirmed,
                ExpiresUtc = settings.Days.HasValue ? DateTime.UtcNow.AddDays(settings.Days.Value) : null
            };
        }

        // Several items take one answer, each on its own; the password is asked once for all of them. One that is refused
        // says why and the others go on.
        private async Task<int> AnswerSeveralAsync(List<string> ids, string wanted, InboxAnswerSettings settings, bool json)
        {
            if (wanted == InboxKindCatalog.ApproveAndAllow) throw new ArgumentException("Allow from now on one item at a time: it grants something that each item names.");
            if (settings.Seen.HasValue) throw new ArgumentException("--seen belongs to one item. Answer that item on its own.");
            List<InboxAnswer> answered = new List<InboxAnswer>();
            int failed = 0;
            List<InboxItem> waiting = await WaitingAsync().ConfigureAwait(false);
            foreach (string id in ids)
            {
                try
                {
                    InboxAnswerBasis basis = await BasisAsync(id, settings, waiting).ConfigureAwait(false);
                    if (basis.Refusal != null)
                    {
                        failed++;
                        HelmConsole.Error.MarkupLine("[red]Not answered:[/] " + Markup.Escape(basis.Refusal));
                        continue;
                    }

                    InboxAnswer? answer = await PostAsync<InboxAnswer>("/api/v1/inbox/" + Uri.EscapeDataString(id) + "/answer", Request(wanted, settings, false, basis)).ConfigureAwait(false);
                    if (answer == null) { failed++; continue; }
                    answered.Add(answer);
                    if (!json) AnsiConsole.MarkupLine("[green]Answered:[/] " + Markup.Escape(id) + " " + Markup.Escape(answer.Option) + (String.IsNullOrEmpty(answer.Message) ? "" : ". " + Markup.Escape(answer.Message)));
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is AdmiralTargetException)
                {
                    failed++;
                    HelmConsole.Error.MarkupLine("[red]Not answered:[/] " + Markup.Escape(id) + ": " + Markup.Escape(ex.Message));
                }
            }

            if (json) WriteResponseJson(answered);
            else if (failed > 0) HelmConsole.Error.MarkupLine(Markup.Escape(failed + " of " + ids.Count + " were not answered."));
            return failed == 0 ? 0 : 1;
        }
    }
}
