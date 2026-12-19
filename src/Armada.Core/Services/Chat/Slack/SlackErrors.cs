namespace Armada.Core.Services.Chat.Slack
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What an error code of Slack means for a person, and whether trying again can help.
    /// </summary>
    internal static class SlackErrors
    {
        internal const string MissingScope = "missing_scope";

        private static readonly Dictionary<string, string> _Permanent = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["invalid_auth"] = "Slack does not accept the token. Copy it again from the Slack app's pages.",
            ["not_authed"] = "Slack does not accept the token. Copy it again from the Slack app's pages.",
            ["token_revoked"] = "The token was revoked. Install the app in the workspace again and enter the new token.",
            ["token_expired"] = "The token expired. Turn token rotation off in the Slack app, install it again and enter the new token.",
            ["account_inactive"] = "The app was removed from the workspace. Install it again and enter the new token.",
            ["not_allowed_token_type"] = "This is another kind of token. BotToken starts with xoxb- and AppToken with xapp-.",
            [MissingScope] = "The Slack app lacks a permission. Compare its scopes with Armada's manifest, then install it again.",
            ["no_permission"] = "The Slack app lacks a permission. Compare its scopes with Armada's manifest, then install it again.",
            ["link_disabled"] = "Socket Mode is turned off in the Slack app. Turn it on, on the page Socket Mode.",
            ["not_in_channel"] = "The app is not in this channel. Invite it there.",
            ["channel_not_found"] = "Slack knows no such channel, or it is private and the app is not in it. Invite the app there.",
            ["is_archived"] = "The channel is archived.",
            ["restricted_action"] = "The workspace does not let the app post in this channel. A workspace admin can allow it.",
            ["restricted_action_read_only_channel"] = "The channel takes no posts.",
            ["restricted_action_thread_only_channel"] = "The channel takes posts only in threads.",
            ["access_denied"] = "Slack refuses the app access.",
            ["msg_too_long"] = "The text is longer than Slack takes.",
            ["no_text"] = "The text is empty."
        };

        private static readonly HashSet<string> _Passing = new HashSet<string>(StringComparer.Ordinal)
        {
            "internal_error", "fatal_error", "service_unavailable", "request_timeout", "team_added_to_org", "org_login_required", "bad_answer"
        };

        internal static ChatConnectorException For(string? error, TimeSpan? retryAfter)
        {
            string code = String.IsNullOrEmpty(error) ? "bad_answer" : error;
            if (code == "ratelimited" || code == "rate_limited" || code == "message_limit_exceeded")
                return new ChatConnectorException(ChatConnectorException.Limited, "Slack asks for a pause.", false, retryAfter ?? TimeSpan.FromSeconds(30));
            if (_Permanent.TryGetValue(code, out string? message)) return new ChatConnectorException(code, message, true);
            return new ChatConnectorException(code, "Slack answered " + code + ".", !_Passing.Contains(code), retryAfter);
        }
    }
}
