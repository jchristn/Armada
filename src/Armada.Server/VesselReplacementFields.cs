namespace Armada.Server
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The fields a vessel replacement body (<c>PUT /api/v1/vessels/{id}</c>, WebSocket <c>update_vessel</c>) must carry.
    /// An update replaces the whole vessel, so a body that sends only the setting being changed would store a vessel
    /// with no name or repository URL. Deserialize the same body into this class (with the same serializer options) and
    /// call <see cref="MissingFieldsMessage"/> before deserializing the <see cref="Armada.Core.Models.Vessel"/> (UT-15).
    /// </summary>
    public sealed class VesselReplacementFields
    {
        #region Public-Members

        /// <summary>Vessel name, or null when the body omits it.</summary>
        public string? Name { get; set; } = null;

        /// <summary>Repository URL, or null when the body omits it.</summary>
        public string? RepoUrl { get; set; } = null;

        /// <summary>Default branch; stays "main" (the vessel default) when omitted, null only when sent as null.</summary>
        public string? DefaultBranch { get; set; } = "main";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The 400 message for a body missing required fields, or null when it has them all.
        /// </summary>
        /// <param name="fields">The body read as this class, or null when it is empty.</param>
        /// <param name="surface">How the caller names the update (for example "PUT /api/v1/vessels/{id}").</param>
        /// <returns>The message, or null.</returns>
        /// <exception cref="ArgumentNullException">The surface is null or empty.</exception>
        public static string? MissingFieldsMessage(VesselReplacementFields? fields, string surface)
        {
            if (String.IsNullOrEmpty(surface)) throw new ArgumentNullException(nameof(surface));
            List<string> missing = new List<string>();
            if (fields == null || String.IsNullOrWhiteSpace(fields.Name)) missing.Add("Name");
            if (fields == null || String.IsNullOrWhiteSpace(fields.RepoUrl)) missing.Add("RepoUrl");
            if (fields != null && String.IsNullOrWhiteSpace(fields.DefaultBranch)) missing.Add("DefaultBranch");
            if (missing.Count == 0) return null;
            return surface + " replaces the whole vessel, and the body is missing " + String.Join(", ", missing)
                + ". Read the vessel (GET /api/v1/vessels/{id}), change the fields you need (for example MaxParallelVoyages),"
                + " and send the whole vessel back.";
        }

        #endregion
    }
}
