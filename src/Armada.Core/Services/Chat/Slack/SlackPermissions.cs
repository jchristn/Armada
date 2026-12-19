namespace Armada.Core.Services.Chat.Slack
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The scopes that Armada's Slack app asks for, and what does not work without each one.
    /// </summary>
    internal static class SlackPermissions
    {
        internal const string Users = "users:read";

        private const string _Names = "The names of channels are not shown, and Armada cannot tell when people from outside read one.";

        internal static readonly List<ChatMissingPermission> All = new List<ChatMissingPermission>
        {
            Of("chat:write", "Armada cannot post."),
            Of("chat:write.customize", "Posts carry the app's name, and the employee's name stands in the text."),
            Of("app_mentions:read", "Messages that mention the app do not arrive."),
            Of("channels:history", "Of a public channel only the messages that mention the app arrive."),
            Of("groups:history", "Of a private channel only the messages that mention the app arrive."),
            Of("im:history", "Direct messages to the app do not arrive, so nobody can link an account or talk to an executive there."),
            Of(Users, "People appear by their Slack id, such as U0ADMIN, and not by name."),
            Of("channels:read", _Names),
            Of("groups:read", _Names.Replace("channels are", "private channels are", StringComparison.Ordinal))
        };

        // Null when Slack did not say what the token may do.
        internal static List<string>? MissingFrom(string? scopes)
        {
            if (String.IsNullOrWhiteSpace(scopes)) return null;
            HashSet<string> given = scopes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
            return All.Select(p => p.Permission).Where(p => !given.Contains(p)).ToList();
        }

        internal static List<ChatMissingPermission> Describe(string? stored)
        {
            string[] names = (stored ?? String.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries);
            return All.Where(p => names.Contains(p.Permission, StringComparer.Ordinal)).Select(p => Of(p.Permission, p.Effect)).ToList();
        }

        private static ChatMissingPermission Of(string permission, string effect)
        {
            return new ChatMissingPermission { Permission = permission, Effect = effect };
        }
    }
}
