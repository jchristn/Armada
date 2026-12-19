namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Security;

    /// <summary>
    /// Runs a program that prints or takes a secret. The value passes through pipes only, never an argument, and the program
    /// does not inherit Armada's own variables. Stateless and thread safe.
    /// </summary>
    internal static class SecretCommand
    {
        internal static Task<ProcessResult> RunAsync(string program, IEnumerable<string> arguments, string? input, int timeoutMs, CancellationToken token)
        {
            return ProcessRunner.RunAsync(program, arguments, input, timeoutMs, token, WithoutArmada);
        }

        // Windows ships some of these as command files, which have to be named with their extension.
        internal static string? Find(string program)
        {
            if (ProcessRunner.Exists(program)) return program;
            if (!OperatingSystem.IsWindows() || Path.HasExtension(program)) return null;
            return new[] { ".exe", ".cmd" }.Select(extension => program + extension).FirstOrDefault(ProcessRunner.Exists);
        }

        private static void WithoutArmada(ProcessStartInfo start)
        {
            foreach (string name in start.Environment.Keys.Where(name => name.StartsWith("ARMADA_", StringComparison.OrdinalIgnoreCase)).ToList()) start.Environment.Remove(name);
        }
    }
}
