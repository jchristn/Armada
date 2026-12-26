namespace Armada.Core.Database
{
    /// <summary>
    /// The merge entries whose mission is Complete. A failed one asks nothing of anybody: the mission's work was done another
    /// way, for example by a rescue that landed, a later entry, or a person who completed it. The entries stay in the merge
    /// queue history.
    /// </summary>
    internal static class SettledMergeEntries
    {
        /// <summary>
        /// Condition on a query of merge_entries that leaves those entries out. An entry without a mission is kept.
        /// </summary>
        internal const string Condition = "NOT EXISTS (SELECT 1 FROM missions WHERE missions.id = merge_entries.mission_id AND missions.status = 'Complete')";
    }
}
