namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The <c>autoApprove</c> option that 2.0.0 removed from a captain's runtime options. The command policy of the captain or
    /// of the employee decides now, so a request that still sends the option is refused: ignoring it would let a captain that
    /// was meant to ask run every command.
    /// </summary>
    public static class RemovedAutoApproveOption
    {
        /// <summary>
        /// The name of the option on the removal list.
        /// </summary>
        public const string RetiredName = "Captain.RuntimeOptionsJson.autoApprove";

        private const string _Key = "autoApprove";

        /// <summary>
        /// The removal notice for a captain whose options hold the switch, or null.
        /// </summary>
        /// <param name="captain">Captain, or null.</param>
        /// <returns>The notice, or null.</returns>
        public static RemovedNotice? Refusal(Captain? captain)
        {
            if (captain == null || String.IsNullOrWhiteSpace(captain.RuntimeOptionsJson)) return null;
            try
            {
                Dictionary<string, JsonElement>? options = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(captain.RuntimeOptionsJson);
                if (options == null || !options.Keys.Any(k => String.Equals(k, _Key, StringComparison.OrdinalIgnoreCase))) return null;
            }
            catch (JsonException)
            {
                return null;
            }

            RetiredSurfaceEntry entry = RetiredSurface.Find(RetiredSurfaceKindEnum.Field, RetiredName)
                ?? throw new InvalidOperationException(RetiredName + " is missing from the removal list.");
            return RemovedNotice.FromEntry(entry);
        }
    }
}
