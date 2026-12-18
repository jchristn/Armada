namespace Armada.Core.Services.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using Armada.Core.Models;

    /// <summary>
    /// What was last seen of tracked work, as its row holds it: the snapshot with the rows that clients page separately.
    /// </summary>
    public class StoredWorkSnapshot
    {
        #region Public-Members

        /// <summary>
        /// The snapshot.
        /// </summary>
        public TrackedWorkSnapshot Snapshot { get; set; } = new TrackedWorkSnapshot();

        /// <summary>
        /// Its mission rows.
        /// </summary>
        public List<TrackedWorkMissionSnapshot> Missions { get; set; } = new List<TrackedWorkMissionSnapshot>();

        /// <summary>
        /// Its target rows.
        /// </summary>
        public List<TrackedWorkTargetSnapshot> Targets { get; set; } = new List<TrackedWorkTargetSnapshot>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public StoredWorkSnapshot()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The stored form of a snapshot.
        /// </summary>
        /// <param name="snapshot">Snapshot.</param>
        /// <returns>JSON.</returns>
        /// <exception cref="ArgumentNullException">Thrown when snapshot is null.</exception>
        public static string Write(TrackedWorkSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            return JsonSerializer.Serialize(new StoredWorkSnapshot { Snapshot = snapshot, Missions = snapshot.Missions, Targets = snapshot.Targets });
        }

        /// <summary>
        /// Read the stored form.
        /// </summary>
        /// <param name="json">JSON, or null.</param>
        /// <returns>The snapshot, or null when there is none that can be read.</returns>
        public static TrackedWorkSnapshot? Read(string? json)
        {
            if (String.IsNullOrEmpty(json)) return null;
            try
            {
                StoredWorkSnapshot? stored = JsonSerializer.Deserialize<StoredWorkSnapshot>(json);
                if (stored == null) return null;
                stored.Snapshot.Missions = stored.Missions;
                stored.Snapshot.Targets = stored.Targets;
                return stored.Snapshot;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
