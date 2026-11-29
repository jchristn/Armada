namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using Armada.Core.Settings;

    /// <summary>
    /// Runtime login paths for tests. A test login that a server, a real platform or a probe may touch lives under the
    /// system temp directory (<see cref="For"/>), and every test server's managed root is a temp directory
    /// (<see cref="Isolate"/>), so a test run never creates anything under the developer's home. Services.SourceGuards
    /// fails when a test file names a login directory or managed root under <c>~</c>, <c>$HOME</c>,
    /// <c>%USERPROFILE%</c> or the real home directory; the only exception is <see cref="HostForm"/>, the unexpanded text
    /// form for tests of path text alone.
    /// </summary>
    public static class TestLoginPaths
    {
        /// <summary>
        /// The product default of <c>RuntimeLogins.ManagedRoot</c> as text, for assertions on the default only.
        /// </summary>
        public static readonly string DefaultManagedRoot = "~/.armada/logins";

        /// <summary>
        /// Root of the throwaway login tree under the system temp directory, created by <see cref="For"/>.
        /// </summary>
        public static string Root => Path.Combine(Path.GetTempPath(), "armada-test-logins");

        /// <summary>
        /// A login directory under <see cref="Root"/>, created (empty) when missing. A server refuses a missing login
        /// directory outside the host's home and managed root when the login is created (ML-13.7, UT-08), and the temp
        /// directory is neither, so the directory exists before a test hands it to a server.
        /// </summary>
        /// <param name="name">Directory name.</param>
        /// <returns>The absolute path.</returns>
        /// <exception cref="ArgumentNullException">name is null or empty.</exception>
        public static string For(string name)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
            string directory = Path.Combine(Root, name);
            Directory.CreateDirectory(directory);
            return directory;
        }

        /// <summary>
        /// The unexpanded host form <c>~/.armada/logins/&lt;name&gt;</c>, for tests of path text only: the model, the
        /// database round trip, the Harbor wire form, a platform with a fake home, or a stubbed client. Never give it to
        /// a running server, a real platform or a probe.
        /// </summary>
        /// <param name="name">Directory name.</param>
        /// <returns>The host form text.</returns>
        /// <exception cref="ArgumentNullException">name is null or empty.</exception>
        public static string HostForm(string name)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
            return DefaultManagedRoot + "/" + name;
        }

        /// <summary>
        /// Keep a test server's runtime logins away from the real home: the managed root goes under the server's temp
        /// directory, and scheduled verification and renewal are off so test logins keep the state the test gave them.
        /// A suite that exercises verification calls it explicitly.
        /// </summary>
        /// <param name="settings">The test server's settings.</param>
        /// <param name="tempDirectory">The test server's temp directory.</param>
        /// <exception cref="ArgumentNullException">settings or tempDirectory is null.</exception>
        public static void Isolate(ArmadaSettings settings, string tempDirectory)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (String.IsNullOrWhiteSpace(tempDirectory)) throw new ArgumentNullException(nameof(tempDirectory));
            settings.RuntimeLogins.ManagedRoot = Path.Combine(tempDirectory, "logins");
            settings.RuntimeLogins.VerificationEnabled = false;
            settings.RuntimeLogins.RenewalEnabled = false;
            // Weathertop pricing is on by default against the public instance; a test server never reaches the internet.
            settings.Weathertop.Enabled = false;
        }
    }
}
