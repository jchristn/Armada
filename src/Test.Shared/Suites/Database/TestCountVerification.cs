namespace Test.Shared.Suites.Database
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;

    /// <summary>
    /// A verification that compares two row counts.
    /// </summary>
    internal sealed class TestCountVerification : ISchemaVerification
    {
        private readonly string _OldSql;
        private readonly string _NewSql;

        /// <inheritdoc />
        public string Name { get; }

        /// <summary>
        /// How often the verification ran.
        /// </summary>
        internal int Runs { get; private set; } = 0;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">Verification name.</param>
        /// <param name="oldSql">Counts the source rows.</param>
        /// <param name="newSql">Counts the moved rows.</param>
        internal TestCountVerification(string name, string oldSql, string newSql)
        {
            Name = name;
            _OldSql = oldSql;
            _NewSql = newSql;
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            Runs++;
            List<string> mismatches = new List<string>();
            long before = await context.CountAsync(_OldSql, token).ConfigureAwait(false);
            long after = await context.CountAsync(_NewSql, token).ConfigureAwait(false);
            if (before != after) mismatches.Add(Name + ": " + before + " old rows, " + after + " moved");
            return mismatches;
        }
    }
}
