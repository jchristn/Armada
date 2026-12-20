namespace Armada.Core.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Decides which agent runtimes a Harbor can launch, so it advertises a runtime as available only when that runtime's
    /// CLI resolves on the PATH (claude, codex, gemini, cursor-agent, mux, opencode, pi; pi must also identify itself in
    /// its <c>--help</c> output, see <see cref="Verifier"/>). The Admiral routes a captain only to
    /// a Harbor that has its runtime, so a Harbor without the CLI is skipped instead of failing every launch. Runtimes
    /// without a CLI (API endpoint, custom) are always available. The resolver is injectable for tests.
    /// </summary>
    public class HarborRuntimeDetector
    {
        #region Public-Members

        /// <summary>
        /// Resolves a command name to the full path of its executable, or null when it is not found. Defaults to a search
        /// of the process's PATH (<see cref="ResolveOnPath"/>).
        /// </summary>
        public Func<string, string?> Resolver
        {
            get => _Resolver;
            set => _Resolver = value ?? throw new ArgumentNullException(nameof(Resolver));
        }

        /// <summary>
        /// Confirms that a resolved executable really is the runtime's CLI, for runtimes whose command name is ambiguous.
        /// Receives the runtime and the resolved path. Defaults to running <c>pi --help</c> for <see cref="AgentRuntimeEnum.Pi"/>
        /// (<see cref="RuntimeDetectionService.IsPiCommand"/>) and accepting every other runtime.
        /// </summary>
        public Func<AgentRuntimeEnum, string, bool> Verifier
        {
            get => _Verifier;
            set => _Verifier = value ?? throw new ArgumentNullException(nameof(Verifier));
        }

        #endregion

        #region Private-Members

        private Func<string, string?> _Resolver = command => CliExecutableResolver.Default.Find(command);
        private Func<AgentRuntimeEnum, string, bool> _Verifier = DefaultVerify;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with the default PATH resolver.
        /// </summary>
        public HarborRuntimeDetector()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The detail of a capability this detector reported, as a message a client words in its language: null when the
        /// detail is the path of the CLI that was found (or empty), which reads the same in every language.
        /// </summary>
        /// <param name="capability">Capability from <see cref="Detect"/>.</param>
        /// <returns>The message, or null.</returns>
        /// <exception cref="ArgumentNullException">capability is null.</exception>
        public static ServerMessage? DetailMessage(HarborCapability capability)
        {
            ArgumentNullException.ThrowIfNull(capability);
            if (capability.Available || String.IsNullOrEmpty(capability.Detail) || !Enum.TryParse(capability.Name, out AgentRuntimeEnum runtime)) return null;
            string? command = CommandFor(runtime);
            if (command != null)
            {
                ServerMessage notFound = new ServerMessage(HarborMessages.RuntimeNotFound, "command", command);
                if (String.Equals(capability.Detail, notFound.Text, StringComparison.Ordinal)) return notFound;
            }

            string ending = new ServerMessage(HarborMessages.RuntimeNotTheCli, "path", String.Empty, "runtime", runtime.ToString()).Text.Substring(1);
            string detail = capability.Detail;
            if (detail.Length > ending.Length + 1 && detail[0] == '\'' && detail.EndsWith(ending, StringComparison.Ordinal))
                return new ServerMessage(HarborMessages.RuntimeNotTheCli, "path", detail.Substring(1, detail.Length - ending.Length - 1), "runtime", runtime.ToString());
            return null;
        }

        /// <summary>
        /// The CLI command a runtime launches (as each runtime class names it), or null for a runtime without one.
        /// </summary>
        /// <param name="runtime">The runtime.</param>
        /// <returns>The command name, or null.</returns>
        public static string? CommandFor(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode: return "claude";
                case AgentRuntimeEnum.Codex: return "codex";
                case AgentRuntimeEnum.Gemini: return "gemini";
                case AgentRuntimeEnum.Cursor: return "cursor-agent";
                case AgentRuntimeEnum.Mux: return "mux";
                case AgentRuntimeEnum.OpenCode: return "opencode";
                case AgentRuntimeEnum.Pi: return "pi";
                case AgentRuntimeEnum.Antigravity: return "agy";
                default: return null;
            }
        }

        /// <summary>
        /// One capability per agent runtime: available when it has no CLI or its CLI resolves, with the resolved path (or
        /// what is missing) in <see cref="HarborCapability.Detail"/>.
        /// </summary>
        /// <returns>The capabilities, in runtime order.</returns>
        public List<HarborCapability> Detect()
        {
            List<HarborCapability> capabilities = new List<HarborCapability>();
            foreach (AgentRuntimeEnum runtime in Enum.GetValues<AgentRuntimeEnum>())
            {
                string? command = CommandFor(runtime);
                if (command == null)
                {
                    capabilities.Add(new HarborCapability { Name = runtime.ToString(), Available = true });
                    continue;
                }

                string? resolved = null;
                try { resolved = _Resolver(command); }
                catch { resolved = null; }

                if (!String.IsNullOrEmpty(resolved))
                {
                    bool verified = false;
                    try { verified = _Verifier(runtime, resolved!); }
                    catch { verified = false; }
                    if (!verified)
                    {
                        capabilities.Add(new HarborCapability
                        {
                            Name = runtime.ToString(),
                            Available = false,
                            Detail = new ServerMessage(HarborMessages.RuntimeNotTheCli, "path", resolved, "runtime", runtime.ToString()).Text
                        });
                        continue;
                    }
                }

                capabilities.Add(new HarborCapability
                {
                    Name = runtime.ToString(),
                    Available = !String.IsNullOrEmpty(resolved),
                    Detail = !String.IsNullOrEmpty(resolved) ? resolved : new ServerMessage(HarborMessages.RuntimeNotFound, "command", command).Text
                });
            }

            return capabilities;
        }

        /// <summary>
        /// Find a command on a PATH with the shared <see cref="CliExecutableResolver"/> rules: a name with a directory part is
        /// checked as given; otherwise each PATH entry is tried. Under Windows rules the extensions .exe, .cmd and .bat are
        /// probed before the extensionless npm sh script, and the npm global folder in %APPDATA% is searched too; elsewhere
        /// only a file with an execute bit matches.
        /// </summary>
        /// <param name="command">Command name or path.</param>
        /// <param name="path">The PATH to search, or null.</param>
        /// <param name="isWindows">Whether to apply Windows executable extensions.</param>
        /// <returns>The full path, or null when not found.</returns>
        public static string? ResolveOnPath(string command, string? path, bool isWindows)
        {
            if (String.IsNullOrWhiteSpace(command)) return null;
            CliExecutableResolver resolver = new CliExecutableResolver
            {
                WindowsRules = isWindows,
                SearchPath = path ?? String.Empty,
                IncludePersistedPath = false
            };
            string? found = resolver.Find(command);
            if (found != null || !isWindows) return found;

            // The npm global folder is where npm installs CLIs on Windows; it is searched after the given PATH.
            CliExecutableResolver npm = new CliExecutableResolver
            {
                WindowsRules = true,
                SearchPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm"),
                IncludePersistedPath = false
            };
            return npm.Find(command);
        }

        #endregion

        #region Private-Methods

        private static bool DefaultVerify(AgentRuntimeEnum runtime, string resolvedPath)
        {
            if (runtime == AgentRuntimeEnum.Pi) return RuntimeDetectionService.IsPiCommand(resolvedPath);
            return true;
        }

        #endregion
    }
}
