namespace Armada.Core.Services.Releases
{
    using Armada.Core.Enums;

    /// <summary>
    /// What one kind of registry allows and how it is used (AG-8.9). See <see cref="RegistryKindRules"/>.
    /// </summary>
    public sealed class RegistryKindRule
    {
        /// <summary>
        /// The kind.
        /// </summary>
        public RegistryKindEnum Kind { get; init; }

        /// <summary>
        /// The name people know it by.
        /// </summary>
        public string Name { get; init; } = "";

        /// <summary>
        /// Whether a version that was deleted can be published again. When it cannot, a registry that reports the version absent has not said that it is free.
        /// </summary>
        public bool DeletedVersionReturns { get; init; }

        /// <summary>
        /// Whether a published version can be pointed at other content, as a container tag can.
        /// </summary>
        public bool VersionMoves { get; init; }

        /// <summary>
        /// Whether a publish of several platforms pushes their index last, so nobody can pull a version that is not complete.
        /// </summary>
        public bool IndexLast { get; init; }

        /// <summary>
        /// Whether one version holds several files that are uploaded one by one.
        /// </summary>
        public bool ManyFiles { get; init; }

        /// <summary>
        /// Whether the registry reports a digest of what it holds. Without one, a version that is already there cannot be told from another build.
        /// </summary>
        public bool ReportsDigest { get; init; } = true;

        /// <summary>
        /// The environment variable the key is delivered in.
        /// </summary>
        public string KeyVariable { get; init; } = "";

        /// <summary>
        /// Days a new key lives at most, or null when the registry sets no limit.
        /// </summary>
        public int? MaxKeyDays { get; init; }

        /// <summary>
        /// The page where a person makes a key, or null when the registry has no common one.
        /// </summary>
        public string? KeyPageUrl { get; init; }

        /// <summary>
        /// The act that takes a version back.
        /// </summary>
        public string WithdrawalAct { get; init; } = "";

        /// <summary>
        /// What publishing here cannot undo, for the person who approves.
        /// </summary>
        public string Permanence { get; init; } = "";

        /// <summary>
        /// The command that pushes one file.
        /// </summary>
        public string PublishCommand { get; init; } = "";

        /// <summary>
        /// The tool's own rehearsal of the push, or null when it has none.
        /// </summary>
        public string? DryRunCommand { get; init; }

        /// <summary>
        /// The command that installs the version into the working directory, or null when there is no common one.
        /// </summary>
        public string? InstallCommand { get; init; }

        /// <summary>
        /// The command that takes a version back, or null when a person does it on the registry's site.
        /// </summary>
        public string? WithdrawCommand { get; init; }
    }
}
