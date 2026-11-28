namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Armada.Core.Enums;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// Host-side runtime login fixtures for Phase 3 tests: a platform whose home and managed root are a scratch folder, a
    /// planner on it, fresh leases, a fake Keychain bridge, and host operations whose every harness executable points at a
    /// path that does not exist unless a test sets a fake. Nothing reads the real ~/.claude, ~/.codex, ~/.gemini or Keychain.
    /// </summary>
    public sealed class RuntimeLoginHostTestKit : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Scratch root (also the fake home directory).
        /// </summary>
        public string Root { get; }

        /// <summary>
        /// The host platform, with home and managed root under <see cref="Root"/>.
        /// </summary>
        public RuntimeLoginPlatformBase Platform { get; }

        /// <summary>
        /// The planner on <see cref="Platform"/>.
        /// </summary>
        public RuntimeLoginEnvironmentPlanner Planner { get; }

        /// <summary>
        /// The host's leases.
        /// </summary>
        public RuntimeLoginLeases Leases { get; } = new RuntimeLoginLeases();

        /// <summary>
        /// The fake Keychain behind <see cref="Bridge"/>.
        /// </summary>
        public FakeClaudeKeychain Keychain { get; } = new FakeClaudeKeychain();

        /// <summary>
        /// A Keychain bridge on <see cref="Keychain"/> (enabled on every OS, so the macOS paths are tested everywhere).
        /// </summary>
        public ClaudeKeychainBridge Bridge { get; }

        /// <summary>
        /// Host environment variables the operations read (host default locations, keyring detection); empty by default.
        /// </summary>
        public Dictionary<string, string> Environment { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// The host operations.
        /// </summary>
        public RuntimeLoginHostOperations Operations { get; }

        #endregion

        #region Private-Members

        private readonly List<FakeLoginCli> _Fakes = new List<FakeLoginCli>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Create the kit.
        /// </summary>
        /// <param name="prefix">Scratch folder prefix.</param>
        /// <param name="useKeychain">Whether the bridge has a (fake) Keychain; false disables it as on Linux and Windows.</param>
        public RuntimeLoginHostTestKit(string prefix, bool useKeychain = false)
        {
            Root = RuntimeLoginTestKit.NewRoot(prefix);
            Platform = (RuntimeLoginPlatformBase)RuntimeLoginPlatforms.For(RuntimeLoginPlatforms.CurrentPlatform());
            Platform.HomeDirectory = Root;
            Platform.EnvironmentLookup = name => null;
            Planner = new RuntimeLoginEnvironmentPlanner(null, Platform);
            Bridge = new ClaudeKeychainBridge(useKeychain ? Keychain : null);
            Operations = new RuntimeLoginHostOperations(Planner, Leases, Bridge);
            Operations.SetEnvironmentLookup(name => Environment.TryGetValue(name, out string? value) ? value : null);
            foreach (AgentRuntimeEnum runtime in Enum.GetValues<AgentRuntimeEnum>())
                Operations.SetExecutable(runtime, System.IO.Path.Combine(Root, "no-such-cli-" + runtime.ToString().ToLowerInvariant()));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Install a fake CLI for a harness.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="stdout">Recorded standard output.</param>
        /// <param name="stderr">Recorded standard error.</param>
        /// <param name="exitCode">Exit code.</param>
        /// <param name="sleepSeconds">Seconds to wait first, or 0.</param>
        /// <returns>The fake.</returns>
        public FakeLoginCli Install(AgentRuntimeEnum runtime, string stdout, string stderr, int exitCode, int sleepSeconds = 0)
        {
            FakeLoginCli fake = FakeLoginCli.Create(runtime.ToString().ToLowerInvariant(), stdout, stderr, exitCode, sleepSeconds);
            _Fakes.Add(fake);
            Operations.SetExecutable(runtime, fake.Path);
            return fake;
        }

        /// <summary>
        /// A login directory under the managed root, created unless told otherwise.
        /// </summary>
        /// <param name="name">Folder name.</param>
        /// <param name="create">Whether to create it.</param>
        /// <returns>The directory.</returns>
        public string LoginDirectory(string name, bool create = true)
        {
            string directory = System.IO.Path.Combine(Platform.ManagedRoot, name);
            if (create) Directory.CreateDirectory(directory);
            return Platform.ResolveDirectory(directory);
        }

        /// <summary>
        /// Write a file (creating parents) and return its path.
        /// </summary>
        /// <param name="path">File path.</param>
        /// <param name="text">Contents.</param>
        /// <returns>The path.</returns>
        public static string WriteFile(string path, string text)
        {
            string? parent = System.IO.Path.GetDirectoryName(path);
            if (parent != null) Directory.CreateDirectory(parent);
            File.WriteAllText(path, text);
            return path;
        }

        /// <summary>
        /// Delete the fakes and the scratch root.
        /// </summary>
        public void Dispose()
        {
            foreach (FakeLoginCli fake in _Fakes) fake.Dispose();
            RuntimeLoginTestKit.DeleteRoot(Root);
        }

        #endregion
    }
}
