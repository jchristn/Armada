namespace Armada.Harbor
{
    using System;
    using System.IO;
    using Armada.Core.Harbor;
    using Armada.Core.Security;

    /// <summary>
    /// <c>armada-harbor --set-secret NAME</c>: enter the value of a secret that lives only on this computer, for a Harbor without
    /// a window. The value comes from standard input and never from an argument.
    /// </summary>
    internal static class HarborSecretCommand
    {
        /// <summary>
        /// The flag.
        /// </summary>
        internal const string Flag = "--set-secret";

        /// <summary>
        /// Run when the flag is there.
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        /// <param name="exitCode">Process exit code.</param>
        /// <returns>False when the flag is not there.</returns>
        internal static bool TryRun(string[] args, out int exitCode)
        {
            exitCode = 0;
            int at = Array.IndexOf(args, Flag);
            if (at < 0) return false;
            string? name = at + 1 < args.Length ? args[at + 1] : null;
            exitCode = String.IsNullOrWhiteSpace(name) ? Fail("Name the secret: armada-harbor " + Flag + " NAME, with the value on standard input.") : Set(HarborAppSettings.OpenHeldSecrets(), name.Trim(), Console.In);
            return true;
        }

        /// <summary>
        /// Read the value and keep it.
        /// </summary>
        /// <param name="store">The store.</param>
        /// <param name="name">Name of the secret.</param>
        /// <param name="input">Where the value comes from.</param>
        /// <returns>Process exit code.</returns>
        internal static int Set(HostSecretStore store, string name, TextReader input)
        {
            if (!Console.IsInputRedirected && ReferenceEquals(input, Console.In)) Console.Error.WriteLine("Paste the value, then press Enter and " + (OperatingSystem.IsWindows() ? "Ctrl+Z, Enter" : "Ctrl+D") + ". It shows on the screen: pipe it in to avoid that.");
            string value = input.ReadToEnd().TrimEnd('\r', '\n');
            if (value.Length == 0) return Fail("No value. Pipe it in, for example from a password manager's command line.");
            try
            {
                if (!store.SetAsync(name, value, null).GetAwaiter().GetResult())
                    return Fail("This computer knows no secret named " + name + ". Create it first with armada secret add " + name + " --harbor <this Harbor's id>, and keep Harbor connected for a moment.");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException || ex is MasterKeyUnavailableException)
            {
                return Fail(ex.Message);
            }

            Console.Out.WriteLine("Stored the value of " + name + " on this computer only. The Admiral is told that it is there, never what it is.");
            return 0;
        }

        private static int Fail(string message)
        {
            Console.Error.WriteLine("ERROR: " + message);
            return 1;
        }
    }
}
