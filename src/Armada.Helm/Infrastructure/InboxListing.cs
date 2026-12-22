namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// Keeps what <c>armada inbox</c> listed on this machine, so that <c>armada inbox answer</c> answers only what the person
    /// read: an item that changed since it was listed, or that was never listed, is refused unless the person says otherwise.
    /// The file lives in the Armada data directory, or where <see cref="FileEnvironmentVariable"/> says.
    /// </summary>
    public static class InboxListing
    {
        /// <summary>
        /// Environment variable that names the file instead of the one in the data directory.
        /// </summary>
        public const string FileEnvironmentVariable = "ARMADA_CLI_INBOX_FILE";

        /// <summary>
        /// How long a listing is kept.
        /// </summary>
        public static readonly TimeSpan KeptFor = TimeSpan.FromDays(7);

        /// <summary>
        /// The most items kept for one Admiral.
        /// </summary>
        public const int MaxItemsPerServer = 2000;

        /// <summary>
        /// The ID the list shows for an item and <c>armada inbox answer</c> takes.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>The ID.</returns>
        /// <exception cref="ArgumentNullException">Thrown when item is null.</exception>
        public static string IdOf(InboxItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return String.IsNullOrEmpty(item.EntityId) ? item.Id : item.EntityId;
        }

        /// <summary>
        /// A hash of what the list shows of an item: what it asks, its options and when it was asked.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>Hex text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when item is null.</exception>
        public static string Fingerprint(InboxItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            StringBuilder text = new StringBuilder();
            text.Append(item.Kind).Append('\n').Append(item.Title).Append('\n').Append(item.Detail).Append('\n').Append(String.Join(",", item.Options)).Append('\n')
                .Append(item.WaitingSinceUtc?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)).Append('\n').Append(item.MissingKind).Append('\n').Append(item.Recommendation).Append('\n')
                .Append(String.Join("\n", item.Escalation?.Options.Select(o => o.Label) ?? Enumerable.Empty<string>()));
            // A proposal whose arguments changed reads as changed, though its title may say the same.
            if (!String.IsNullOrEmpty(item.ArgumentsBasis)) text.Append('\n').Append(item.ArgumentsBasis);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()))).Substring(0, 16).ToLowerInvariant();
        }

        /// <summary>
        /// Compare an item with what was listed of it.
        /// </summary>
        /// <param name="listed">What was listed, or null.</param>
        /// <param name="current">The item as it waits now, or null when it no longer waits.</param>
        /// <returns>The comparison.</returns>
        public static InboxListingCheckEnum Compare(InboxListedItem? listed, InboxItem? current)
        {
            if (current == null) return InboxListingCheckEnum.NotWaiting;
            if (listed == null) return InboxListingCheckEnum.NotListed;
            return String.Equals(listed.Fingerprint, Fingerprint(current), StringComparison.Ordinal) ? InboxListingCheckEnum.Same : InboxListingCheckEnum.Changed;
        }

        /// <summary>
        /// The file.
        /// </summary>
        /// <returns>Path.</returns>
        public static string FilePath()
        {
            string? named = Environment.GetEnvironmentVariable(FileEnvironmentVariable);
            return String.IsNullOrWhiteSpace(named) ? Path.Combine(TuiPaths.DataDirectory(), "cli-inbox.json") : Path.GetFullPath(named);
        }

        /// <summary>
        /// Remember the items a list showed. An item listed again replaces what was kept of it.
        /// </summary>
        /// <param name="server">Base URL of the Admiral.</param>
        /// <param name="items">The items shown.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>False when the file could not be written.</returns>
        /// <exception cref="ArgumentNullException">Thrown when server or items is null.</exception>
        public static bool Record(string server, IEnumerable<InboxItem> items, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(server);
            ArgumentNullException.ThrowIfNull(items);
            InboxListingFile file = Load();
            List<InboxListedItem> shown = items.Select(i => new InboxListedItem { Id = IdOf(i), Kind = i.Kind, WaitingSinceUtc = i.WaitingSinceUtc, Fingerprint = Fingerprint(i), ListedUtc = nowUtc }).ToList();
            List<InboxListedItem> kept = file.Servers.TryGetValue(server, out List<InboxListedItem>? before) ? before : new List<InboxListedItem>();
            file.Servers[server] = shown.Concat(kept.Where(k => shown.All(s => s.Id != k.Id) && nowUtc - k.ListedUtc < KeptFor)).Take(MaxItemsPerServer).ToList();
            foreach (string old in file.Servers.Where(s => s.Value.Count == 0 || s.Value.All(i => nowUtc - i.ListedUtc >= KeptFor)).Select(s => s.Key).ToList()) file.Servers.Remove(old);
            try
            {
                string path = FilePath();
                string? directory = Path.GetDirectoryName(path);
                if (!String.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(file));
                File.Move(temporary, path, true);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// What the last list on this machine showed of an item, or null.
        /// </summary>
        /// <param name="server">Base URL of the Admiral.</param>
        /// <param name="id">The ID the list showed.</param>
        /// <returns>The listed item, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when server or id is null.</exception>
        public static InboxListedItem? Find(string server, string id)
        {
            ArgumentNullException.ThrowIfNull(server);
            ArgumentNullException.ThrowIfNull(id);
            return Load().Servers.TryGetValue(server, out List<InboxListedItem>? items) ? items.FirstOrDefault(i => i.Id == id) : null;
        }

        private static InboxListingFile Load()
        {
            try
            {
                string path = FilePath();
                if (!File.Exists(path)) return new InboxListingFile();
                InboxListingFile? file = JsonSerializer.Deserialize<InboxListingFile>(File.ReadAllText(path));
                if (file?.Servers == null) return new InboxListingFile();
                return new InboxListingFile { Servers = new Dictionary<string, List<InboxListedItem>>(file.Servers, StringComparer.Ordinal) };
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                return new InboxListingFile();
            }
        }
    }
}
