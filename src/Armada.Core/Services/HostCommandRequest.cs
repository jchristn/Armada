namespace Armada.Core.Services
{
    using System.Collections.Generic;

    /// <summary>
    /// A request to run a host command (typically git or gh) in a working directory. Used by the host
    /// executor seam so the Admiral can run the command in-process (Local mode) or delegate it to a Harbor
    /// (Split mode) through the identical shape.
    /// </summary>
    public class HostCommandRequest
    {
        #region Public-Members

        /// <summary>
        /// Executable to run (for example "git" or "gh"). Required.
        /// </summary>
        public string Executable
        {
            get => _Executable;
            set => _Executable = string.IsNullOrWhiteSpace(value) ? "git" : value.Trim();
        }

        /// <summary>
        /// Working directory for the command.
        /// </summary>
        public string WorkingDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Command-line arguments, in order.
        /// </summary>
        public List<string> Arguments { get; set; } = new List<string>();

        /// <summary>
        /// Optional data to write to the command's standard input. Null to leave stdin closed.
        /// </summary>
        public string? StandardInput { get; set; } = null;

        /// <summary>
        /// Optional environment variables set for the command (added to, or overriding, the inherited environment).
        /// Applied by the local executor; null leaves the environment unchanged.
        /// </summary>
        public Dictionary<string, string>? Environment { get; set; } = null;

        /// <summary>
        /// Timeout in milliseconds. Clamped to a minimum of 0 (0 means no explicit timeout); defaults to
        /// 120000.
        /// </summary>
        public int TimeoutMs
        {
            get => _TimeoutMs;
            set => _TimeoutMs = value < 0 ? 0 : value;
        }

        /// <summary>
        /// Non-zero exit codes that are an answer rather than a failure, declared by the caller that interprets them (for
        /// example 1 from <c>git show-ref --verify --quiet</c> for a missing ref, or from <c>git grep</c> for no match). A
        /// Harbor does not report such an exit as a failure in its activity log. Never null; empty means only 0 succeeds.
        /// </summary>
        public List<int> ExpectedExitCodes
        {
            get => _ExpectedExitCodes;
            set => _ExpectedExitCodes = value ?? new List<int>();
        }

        /// <summary>
        /// What the command is for: routine git work (the default), a check run, an operator's command, or
        /// a usage capture probe. A Harbor collapses routine work in its activity log and shows the others.
        /// </summary>
        public HostCommandKindEnum Kind { get; set; } = HostCommandKindEnum.Routine;

        /// <summary>
        /// Serialized <see cref="UsageProbeHost"/> (safe profile reference and probe configuration, never
        /// credential contents), set only when <see cref="Kind"/> is
        /// <see cref="HostCommandKindEnum.UsageProbe"/>. The host that runs the request deserializes it and
        /// invokes the host-side usage helper rather than an executable.
        /// </summary>
        public string? UsageProbeJson { get; set; } = null;

        /// <summary>
        /// The secrets this command is handed (AG-8.5), or null for none. Read by a Harbor,
        /// which hands them to the command. A command on the Admiral's host gets its secrets from <see cref="SecretMaterial"/>.
        /// </summary>
        [Armada.Core.Services.CollectionBound(Armada.Core.Services.CollectionLimits.MaxConfigItems)]
        public List<Armada.Core.Harbor.HarborSecret>? Secrets { get; set; } = null;

        /// <summary>
        /// What a command of this host is handed, or null. It holds values and is never sent or stored.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public Armada.Core.Services.Secrets.SecretRunMaterial? SecretMaterial { get; set; } = null;

        /// <summary>
        /// Optional short name for the command in a Harbor's activity log (for example the check's name), or null.
        /// </summary>
        public string? Label { get; set; } = null;

        #endregion

        #region Private-Members

        private string _Executable = "git";
        private int _TimeoutMs = 120000;
        private List<int> _ExpectedExitCodes = new List<int>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public HostCommandRequest()
        {
        }

        #endregion
    }
}
