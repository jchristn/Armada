namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Helper methods for serializing and deserializing runtime-specific captain options.
    /// </summary>
    public static class CaptainRuntimeOptions
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _SerializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Serialize a runtime options payload to JSON.
        /// </summary>
        public static string? Serialize<T>(T? value) where T : class
        {
            if (value == null) return null;
            return JsonSerializer.Serialize(value, _SerializerOptions);
        }

        /// <summary>
        /// Deserialize a runtime options payload from JSON.
        /// </summary>
        public static T? Deserialize<T>(string? json) where T : class
        {
            if (String.IsNullOrWhiteSpace(json)) return null;
            return JsonSerializer.Deserialize<T>(json, _SerializerOptions);
        }

        /// <summary>
        /// Retrieve typed Mux options for a captain.
        /// Returns null when the captain is null or has no runtime options payload.
        /// </summary>
        public static MuxCaptainOptions? GetMuxOptions(Captain? captain)
        {
            if (captain == null) return null;
            return Deserialize<MuxCaptainOptions>(captain.RuntimeOptionsJson);
        }

        /// <summary>
        /// The captain to hand to a runtime for one launch. With a null override, or one equal to what the captain's policy
        /// already says, the captain itself is returned; otherwise a copy whose policy is Bypass or Refuse (the stored captain
        /// is never changed).
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <param name="autoApprove">Whether this launch runs with the bypass flag, or null to keep the captain's policy.</param>
        /// <returns>The captain to launch with.</returns>
        /// <exception cref="ArgumentNullException">The captain is null.</exception>
        public static Captain WithEffectiveAutoApprove(Captain captain, bool? autoApprove)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (!autoApprove.HasValue || GetAutoApprove(captain) == autoApprove.Value) return captain;

            Captain copy = JsonSerializer.Deserialize<Captain>(JsonSerializer.Serialize(captain, _SerializerOptions), _SerializerOptions)
                ?? throw new InvalidOperationException("Could not copy captain " + captain.Id + ".");
            copy.CliPermissionPolicy = autoApprove.Value ? CliPermissionPolicyEnum.Bypass : CliPermissionPolicyEnum.Refuse;
            return copy;
        }

        /// <summary>
        /// Whether a CLI captain runs with its runtime's auto-approve or permission-bypass flag. The launch plan resolved the
        /// policy and put it on the captain it hands over; a captain without one runs with the flag.
        /// </summary>
        /// <param name="captain">Captain, or null.</param>
        /// <returns>True when the flag is used.</returns>
        public static bool GetAutoApprove(Captain? captain)
        {
            return captain?.CliPermissionPolicy == null || captain.CliPermissionPolicy == CliPermissionPolicyEnum.Bypass;
        }

        #endregion
    }
}
