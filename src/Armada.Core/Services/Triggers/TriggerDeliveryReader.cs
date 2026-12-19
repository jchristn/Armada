namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads what a delivery says (AG-5.7): a GitHub delivery of the five events a trigger understands, an Armada event, or
    /// the body of a webhook, which is taken as it is. It also decides whether the trigger takes the delivery at all.
    /// Stateless.
    /// </summary>
    public static class TriggerDeliveryReader
    {
        #region Public-Members

        /// <summary>
        /// The GitHub events a trigger understands.
        /// </summary>
        public static IReadOnlyList<string> GitHubEvents { get; } = new[] { "issues", "pull_request", "issue_comment", "release", "workflow_run" };

        /// <summary>
        /// The longest summary.
        /// </summary>
        public const int MaxSummaryLength = 300;

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a GitHub delivery and decide whether the trigger takes it.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="eventName">X-GitHub-Event.</param>
        /// <param name="body">The body.</param>
        /// <returns>What it says.</returns>
        /// <exception cref="ArgumentNullException">The trigger or body is null.</exception>
        public static TriggerDelivery ReadGitHub(Trigger trigger, string? eventName, byte[] body)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(body);
            string name = (eventName ?? "").Trim();
            TriggerDelivery delivery = new TriggerDelivery { EventName = name, Source = UntrustedSourceEnum.GitHubEvent };
            if (name == "ping") return Ignore(delivery, "GitHub's ping when the webhook is set up.");
            if (!GitHubEvents.Contains(name, StringComparer.Ordinal)) return Ignore(delivery, "A GitHub event a trigger does not take: " + Clip(name, 60) + ".");
            if (trigger.EventTypes.Count > 0 && !trigger.EventTypes.Contains(name, StringComparer.Ordinal)) return Ignore(delivery, "This trigger does not take " + name + " events.");

            GitHubWebhookPayload? payload;
            try
            {
                payload = JsonSerializer.Deserialize<GitHubWebhookPayload>(body, _Json);
            }
            catch (JsonException)
            {
                payload = null;
            }

            if (payload == null) return Ignore(delivery, "The body is not a GitHub delivery.");
            delivery.Action = payload.Action;
            delivery.Repository = payload.Repository?.FullName;
            if (!String.IsNullOrEmpty(trigger.Filter) && !String.Equals(trigger.Filter, delivery.Repository, StringComparison.OrdinalIgnoreCase))
                return Ignore(delivery, "A delivery of another repository.");
            string repo = delivery.Repository ?? "repository";
            switch (name)
            {
                case "issues":
                case "pull_request":
                    GitHubWebhookItem? item = name == "issues" ? payload.Issue : payload.PullRequest;
                    if (item == null) return Ignore(delivery, "The delivery names no " + (name == "issues" ? "issue" : "pull request") + ".");
                    FromItem(delivery, item, repo, name == "pull_request" || item.PullRequest != null);
                    delivery.Summary = Clip((delivery.SourceType == "issue" ? "Issue " : "Pull request ") + delivery.SourceId + " " + (payload.Action ?? "changed") + ": " + item.Title, MaxSummaryLength);
                    break;
                case "issue_comment":
                    if (payload.Issue != null) FromItem(delivery, payload.Issue, repo, payload.Issue.PullRequest != null);
                    delivery.SourceType = null;
                    delivery.Body = payload.Comment?.Body;
                    delivery.Url = payload.Comment?.HtmlUrl ?? delivery.Url;
                    delivery.Summary = Clip("Comment by " + (payload.Comment?.User?.Login ?? "someone") + " on " + (delivery.SourceId ?? repo) + ": " + payload.Issue?.Title, MaxSummaryLength);
                    break;
                case "release":
                    delivery.SourceId = repo + "@" + (payload.Release?.TagName ?? "release");
                    delivery.Title = payload.Release?.Name ?? payload.Release?.TagName;
                    delivery.Body = payload.Release?.Body;
                    delivery.Url = payload.Release?.HtmlUrl;
                    delivery.Summary = Clip("Release " + delivery.SourceId + " " + (payload.Action ?? "changed"), MaxSummaryLength);
                    break;
                case "workflow_run":
                    delivery.SourceId = repo + "/runs/" + (payload.WorkflowRun?.Id ?? 0).ToString(CultureInfo.InvariantCulture);
                    delivery.Title = payload.WorkflowRun?.Name;
                    delivery.Url = payload.WorkflowRun?.HtmlUrl;
                    delivery.Summary = Clip("Workflow " + (payload.WorkflowRun?.Name ?? "run") + " on " + repo + " " + (payload.WorkflowRun?.Conclusion ?? payload.WorkflowRun?.Status ?? payload.Action ?? "changed"), MaxSummaryLength);
                    break;
            }

            return delivery;
        }

        /// <summary>
        /// Read an Armada event and decide whether an Event trigger takes it.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="armadaEvent">The event.</param>
        /// <returns>What it says.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static TriggerDelivery ReadEvent(Trigger trigger, ArmadaEvent armadaEvent)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(armadaEvent);
            TriggerDelivery delivery = new TriggerDelivery
            {
                EventName = armadaEvent.EventType,
                VesselId = armadaEvent.VesselId,
                SourceId = armadaEvent.Id,
                Title = armadaEvent.Message,
                Body = armadaEvent.Payload,
                CauseLineageId = armadaEvent.LineageId,
                Source = UntrustedSourceEnum.WebhookPayload,
                Summary = Clip(armadaEvent.EventType + ": " + armadaEvent.Message, MaxSummaryLength)
            };
            if (!TakesEventType(trigger, armadaEvent.EventType)) return Ignore(delivery, "This trigger does not take " + armadaEvent.EventType + " events.");
            if (!String.IsNullOrEmpty(trigger.Filter) && !String.Equals(trigger.Filter, armadaEvent.VesselId, StringComparison.Ordinal)) return Ignore(delivery, "An event of another vessel.");
            return delivery;
        }

        /// <summary>
        /// Read a message of a chat and decide whether a Chat trigger takes it, by its channel, its sender and its words.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="message">The message.</param>
        /// <returns>What it says.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static TriggerDelivery ReadChat(Trigger trigger, ChatEvent message)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(message);
            string writer = message.AccountName ?? message.AccountId ?? "somebody";
            TriggerDelivery delivery = new TriggerDelivery
            {
                EventName = message.UserId != null ? "message" : "unlinked_message",
                SourceId = message.Id,
                Body = message.Text,
                Source = UntrustedSourceEnum.ChatMessage,
                Summary = Clip(writer + ": " + message.Text, MaxSummaryLength)
            };
            if (!String.Equals(trigger.ChatLinkId, message.LinkId, StringComparison.Ordinal)) return Ignore(delivery, "A message of another channel.");
            if (!String.IsNullOrEmpty(trigger.ChatSender) && !String.Equals(trigger.ChatSender, message.UserId, StringComparison.Ordinal) && !String.Equals(trigger.ChatSender, message.AccountId, StringComparison.Ordinal))
                return Ignore(delivery, "A message of another sender.");
            return HasWords(trigger.Filter, message.Text) ? delivery : Ignore(delivery, "It has none of the words.");
        }

        /// <summary>
        /// Whether a text has one of some words or phrases, whole and in any case.
        /// </summary>
        /// <param name="words">Words or phrases, separated by commas; null or empty takes every text.</param>
        /// <param name="text">Text.</param>
        /// <returns>True when it has one.</returns>
        public static bool HasWords(string? words, string? text)
        {
            List<string> wanted = (words ?? String.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            return wanted.Count == 0 || wanted.Any(w => HasWord(text ?? String.Empty, w));
        }

        /// <summary>
        /// Read the body of a webhook. A webhook trigger takes every delivery; the body is passed on as it is.
        /// </summary>
        /// <param name="body">The body.</param>
        /// <returns>What it says.</returns>
        /// <exception cref="ArgumentNullException">The body is null.</exception>
        public static TriggerDelivery ReadWebhook(byte[] body)
        {
            ArgumentNullException.ThrowIfNull(body);
            string text = Encoding.UTF8.GetString(body);
            return new TriggerDelivery
            {
                EventName = "webhook",
                Body = text,
                Source = UntrustedSourceEnum.WebhookPayload,
                Summary = "Webhook delivery of " + body.Length.ToString(CultureInfo.InvariantCulture) + " bytes"
            };
        }

        /// <summary>
        /// Whether an Event trigger takes an event type: a type it names, or one under a prefix it names as <c>prefix.*</c>.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="eventType">The event type.</param>
        /// <returns>True when it takes it.</returns>
        public static bool TakesEventType(Trigger trigger, string? eventType)
        {
            if (trigger == null || String.IsNullOrEmpty(eventType)) return false;
            foreach (string type in trigger.EventTypes)
            {
                if (type.EndsWith(".*", StringComparison.Ordinal))
                {
                    if (eventType.StartsWith(type.Substring(0, type.Length - 1), StringComparison.Ordinal)) return true;
                }
                else if (String.Equals(type, eventType, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Cut a text to a length, on one line.
        /// </summary>
        /// <param name="text">Text, or null.</param>
        /// <param name="length">The most characters.</param>
        /// <returns>The text.</returns>
        public static string Clip(string? text, int length)
        {
            string flat = (text ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
            return flat.Length <= length ? flat : flat.Substring(0, length - 3).TrimEnd() + "...";
        }

        #endregion

        #region Private-Methods

        // Scripts without spaces between words have no edges to look for, so only letters of the Latin kind need one.
        private static bool HasWord(string text, string word)
        {
            for (int at = text.IndexOf(word, StringComparison.OrdinalIgnoreCase); at >= 0; at = text.IndexOf(word, at + 1, StringComparison.OrdinalIgnoreCase))
            {
                int end = at + word.Length;
                bool starts = at == 0 || !IsSpacedLetter(text[at - 1]) || !IsSpacedLetter(word[0]);
                bool ends = end >= text.Length || !IsSpacedLetter(text[end]) || !IsSpacedLetter(word[word.Length - 1]);
                if (starts && ends) return true;
            }

            return false;
        }

        // Letters and digits below the East Asian scripts, whose words are written with spaces.
        private static bool IsSpacedLetter(char letter)
        {
            return letter < 0x2E80 && Char.IsLetterOrDigit(letter);
        }

        private static void FromItem(TriggerDelivery delivery, GitHubWebhookItem item, string repo, bool pullRequest)
        {
            delivery.SourceType = pullRequest ? "pull_request" : "issue";
            delivery.Source = pullRequest ? UntrustedSourceEnum.GitHubPullRequest : UntrustedSourceEnum.GitHubIssue;
            delivery.SourceId = repo + "#" + item.Number.ToString(CultureInfo.InvariantCulture);
            delivery.Title = item.Title;
            delivery.Body = item.Body;
            delivery.Url = item.HtmlUrl;
            delivery.Closed = String.Equals(item.State, "closed", StringComparison.OrdinalIgnoreCase);
            delivery.Labels = (item.Labels ?? new List<GitHubWebhookLabel>()).Select(l => l.Name ?? "").Where(l => l.Length > 0).Take(CollectionLimits.MaxConfigItems).ToList();
        }

        private static TriggerDelivery Ignore(TriggerDelivery delivery, string reason)
        {
            delivery.IgnoredBecause = reason;
            if (String.IsNullOrEmpty(delivery.Summary)) delivery.Summary = Clip(String.IsNullOrEmpty(delivery.EventName) ? "Delivery" : delivery.EventName, MaxSummaryLength);
            return delivery;
        }

        #endregion
    }
}
