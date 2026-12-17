namespace Test.Shared.Suites.Database
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;

    /// <summary>
    /// A data step whose work a test supplies.
    /// </summary>
    internal sealed class TestDataStep : ISchemaDataStep
    {
        private readonly Func<SchemaStepContext, CancellationToken, Task> _Work;

        /// <inheritdoc />
        public string Name { get; }

        /// <inheritdoc />
        public int Revision { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">Step name.</param>
        /// <param name="revision">Step revision.</param>
        /// <param name="work">What the step does.</param>
        internal TestDataStep(string name, int revision, Func<SchemaStepContext, CancellationToken, Task> work)
        {
            Name = name;
            Revision = revision;
            _Work = work;
        }

        /// <inheritdoc />
        public Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            return _Work(context, token);
        }
    }
}
