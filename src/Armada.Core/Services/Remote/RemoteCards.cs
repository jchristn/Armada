namespace Armada.Core.Services.Remote
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;

    /// <summary>
    /// Reads Agent Cards into <see cref="RemoteCardShape"/> and compares two of them, so a person sees what changed before
    /// accepting a changed card (AG-4.13).
    /// </summary>
    public static class RemoteCards
    {
        /// <summary>
        /// Most lines a diff of two cards has; the last says how many more there were.
        /// </summary>
        public const int MaxChanges = 200;

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        /// <summary>
        /// Read a card, or null when the JSON is no card.
        /// </summary>
        /// <param name="json">The card's JSON.</param>
        /// <returns>The shape or null.</returns>
        public static RemoteCardShape? Read(string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonSerializer.Deserialize<RemoteCardShape>(json, _Json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// The addresses a card names for its interfaces.
        /// </summary>
        /// <param name="json">The card's JSON, or null.</param>
        /// <returns>The addresses, in the order of the card.</returns>
        public static List<string> Addresses(string? json)
        {
            return (Read(json)?.SupportedInterfaces ?? new List<RemoteCardInterface>()).Select(i => i.ProtocolBinding + " " + i.Url).ToList();
        }

        /// <summary>
        /// What changed from one card to another, one line a field, in a fixed order. Empty when nothing Armada compares
        /// changed.
        /// </summary>
        /// <param name="before">The accepted card's JSON.</param>
        /// <param name="after">The new card's JSON.</param>
        /// <returns>The lines.</returns>
        public static List<string> Diff(string? before, string? after)
        {
            RemoteCardShape a = Read(before) ?? new RemoteCardShape();
            RemoteCardShape b = Read(after) ?? new RemoteCardShape();
            List<string> lines = new List<string>();
            Field(lines, "name", a.Name, b.Name);
            Field(lines, "description", a.Description, b.Description);
            Field(lines, "version", a.Version, b.Version);
            Field(lines, "interfaces", Join(a.SupportedInterfaces.Select(i => i.ProtocolBinding + " " + i.Url)), Join(b.SupportedInterfaces.Select(i => i.ProtocolBinding + " " + i.Url)));
            Field(lines, "streaming", (a.Capabilities?.Streaming ?? false).ToString(), (b.Capabilities?.Streaming ?? false).ToString());
            Field(lines, "push notifications", (a.Capabilities?.PushNotifications ?? false).ToString(), (b.Capabilities?.PushNotifications ?? false).ToString());
            Field(lines, "input modes", Join(a.DefaultInputModes), Join(b.DefaultInputModes));
            Field(lines, "output modes", Join(a.DefaultOutputModes), Join(b.DefaultOutputModes));
            Field(lines, "signatures", a.Signatures.Count.ToString(), b.Signatures.Count.ToString());
            Dictionary<string, RemoteCardSkill> oldSkills = Skills(a);
            Dictionary<string, RemoteCardSkill> newSkills = Skills(b);
            foreach (string id in oldSkills.Keys.Where(k => !newSkills.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal)) lines.Add("skill removed: " + id);
            foreach (string id in newSkills.Keys.Where(k => !oldSkills.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal)) lines.Add("skill added: " + id + " (" + newSkills[id].Name + ")");
            foreach (string id in newSkills.Keys.Where(oldSkills.ContainsKey).OrderBy(k => k, StringComparer.Ordinal))
            {
                if (!String.Equals(oldSkills[id].Name, newSkills[id].Name, StringComparison.Ordinal) || !String.Equals(oldSkills[id].Description, newSkills[id].Description, StringComparison.Ordinal))
                    lines.Add("skill changed: " + id);
            }

            if (lines.Count <= MaxChanges) return lines;
            int more = lines.Count - (MaxChanges - 1);
            lines = lines.Take(MaxChanges - 1).ToList();
            lines.Add("... and " + more + " more changes");
            return lines;
        }

        private static Dictionary<string, RemoteCardSkill> Skills(RemoteCardShape card)
        {
            Dictionary<string, RemoteCardSkill> skills = new Dictionary<string, RemoteCardSkill>(StringComparer.Ordinal);
            foreach (RemoteCardSkill skill in card.Skills) skills[skill.Id ?? skill.Name ?? String.Empty] = skill;
            return skills;
        }

        private static void Field(List<string> lines, string name, string? before, string? after)
        {
            if (!String.Equals(before ?? String.Empty, after ?? String.Empty, StringComparison.Ordinal)) lines.Add(name + ": " + Show(before) + " -> " + Show(after));
        }

        private static string Show(string? value)
        {
            if (String.IsNullOrEmpty(value)) return "(none)";
            return value.Length > 120 ? value.Substring(0, 120) + "..." : value;
        }

        private static string Join(IEnumerable<string?> values)
        {
            return String.Join(", ", values.Where(v => !String.IsNullOrWhiteSpace(v)));
        }
    }
}
