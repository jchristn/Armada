namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Holds the runs a trigger started to the part of the authority a person chose for it (AG-5.7). A lineage a trigger
    /// opened, and every lineage it caused in turn, may use only the kinds the trigger names; where a chain passes through
    /// several triggers, only the kinds all of them name. Thread safe.
    /// </summary>
    public sealed class TriggerAuthorityLimit : ILineageAuthorityLimit
    {
        #region Private-Members

        private const int _MaxChain = 64;
        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">The database is null.</exception>
        public TriggerAuthorityLimit(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<HashSet<AuthorityKindEnum>?> ReadAllowedKindsAsync(string tenantId, string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) return null;
            HashSet<AuthorityKindEnum>? allowed = null;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            string? next = lineageId;
            while (!String.IsNullOrEmpty(next) && seen.Add(next) && seen.Count <= _MaxChain)
            {
                Lineage? lineage = await _Database.Lineages.ReadAsync(next, token).ConfigureAwait(false);
                if (lineage == null) break;
                if (lineage.RootKind == LineageRootKindEnum.Trigger && !String.IsNullOrEmpty(lineage.RootReference))
                {
                    Trigger? trigger = await _Database.Triggers.ReadByIdAsync(lineage.RootReference, token).ConfigureAwait(false);

                    // A trigger that is gone grants nothing: its runs keep no authority it named.
                    HashSet<AuthorityKindEnum> kinds = trigger == null ? new HashSet<AuthorityKindEnum>() : new HashSet<AuthorityKindEnum>(trigger.AuthorityKinds);
                    if (allowed == null) allowed = kinds;
                    else allowed.IntersectWith(kinds);
                }

                next = lineage.CausedByLineageId;
            }

            return allowed;
        }

        #endregion
    }
}
