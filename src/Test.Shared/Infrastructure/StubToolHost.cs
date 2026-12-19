namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// A host that has some tools and answers for their versions.
    /// </summary>
    public sealed class StubToolHost : IHostCommandExecutor
    {
        /// <summary>Output by command line, for example "dotnet --version".</summary>
        public Dictionary<string, string> Answers { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>How many commands were run.</summary>
        public int Runs { get; private set; } = 0;

        /// <summary>Whether the host went away.</summary>
        public bool Gone { get; set; } = false;

        /// <inheritdoc />
        public Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
        {
            Runs++;
            if (Gone) throw new InvalidOperationException("The Harbor went away.");
            List<string> words = request.Executable == "/bin/sh" ? request.Arguments.Skip(3).ToList() : new[] { request.Executable }.Concat(request.Arguments).ToList();
            string line = String.Join(" ", words);
            string? match = Answers.Keys.FirstOrDefault(k => line.EndsWith(k, StringComparison.Ordinal));
            if (match != null) return Task.FromResult(new HostCommandResult { ExitCode = 0, StandardOutput = Answers[match] });
            if (request.Executable != "/bin/sh") throw new Win32Exception(2);
            return Task.FromResult(new HostCommandResult { ExitCode = 127, StandardError = "not found" });
        }
    }
}
