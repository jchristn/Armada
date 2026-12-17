namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The <c>configDirectory</c> option that 2.0.0 removed from a Mux captain's runtime options. A Mux runtime login
    /// (<see cref="Captain.LoginId"/>) holds the directory now. A captain that still has the option and no login is refused,
    /// at save and at launch, because ignoring it would run the captain with the host's own Mux configuration and account.
    /// </summary>
    public static class RemovedMuxConfigDirectory
    {
        #region Public-Members

        /// <summary>
        /// The name of the option on the removal list.
        /// </summary>
        public const string RetiredName = "Captain.RuntimeOptionsJson.configDirectory";

        #endregion

        #region Private-Members

        private const string _Key = "configDirectory";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The directory a Mux captain still names in its runtime options, or null when it names none, the captain runs
        /// another harness, or the options cannot be read.
        /// </summary>
        /// <param name="captain">Captain, or null.</param>
        /// <returns>The directory, or null.</returns>
        public static string? Read(Captain? captain)
        {
            if (captain == null || captain.Runtime != AgentRuntimeEnum.Mux) return null;
            Dictionary<string, JsonElement>? values = Parse(captain.RuntimeOptionsJson);
            if (values == null || !values.TryGetValue(_Key, out JsonElement value)) return null;
            try
            {
                string? directory = JsonSerializer.Deserialize<string>(value);
                return String.IsNullOrWhiteSpace(directory) ? null : directory.Trim();
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// The removal notice for a captain that names a directory in its options and has no login, or null when the captain
        /// may be saved and launched.
        /// </summary>
        /// <param name="captain">Captain, or null.</param>
        /// <returns>The notice, or null.</returns>
        public static RemovedNotice? Refusal(Captain? captain)
        {
            if (captain == null || !String.IsNullOrEmpty(captain.LoginId) || Read(captain) == null) return null;
            RetiredSurfaceEntry entry = RetiredSurface.Find(RetiredSurfaceKindEnum.Field, RetiredName)
                ?? throw new InvalidOperationException(RetiredName + " is missing from the removal list.");
            return RemovedNotice.FromEntry(entry);
        }

        /// <summary>
        /// Drop the option from a captain that has a login, which supplies the directory. Other options are kept.
        /// </summary>
        /// <param name="captain">Captain to change in place.</param>
        /// <exception cref="ArgumentNullException">captain is null.</exception>
        public static void DropWhenBound(Captain captain)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (String.IsNullOrEmpty(captain.LoginId) || captain.Runtime != AgentRuntimeEnum.Mux) return;
            Dictionary<string, JsonElement>? values = Parse(captain.RuntimeOptionsJson);
            if (values == null || !values.Remove(_Key)) return;
            captain.RuntimeOptionsJson = JsonSerializer.Serialize(values);
        }

        #endregion

        #region Private-Methods

        private static Dictionary<string, JsonElement>? Parse(string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
