namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server;

    /// <summary>
    /// Remembers a server's runtime login host operations and API key writer so a test can replace them and put them
    /// back afterwards. Not thread safe.
    /// </summary>
    public sealed class RuntimeLoginOperationsSnapshot
    {
        private readonly RuntimeLoginAccessService _Access;
        private readonly IRuntimeLoginOperations? _Operations;
        private readonly Func<RuntimeLogin, string, CancellationToken, Task>? _ApiKeyWriter;

        /// <summary>
        /// Capture the current operations and API key writer.
        /// </summary>
        /// <param name="access">Runtime login access of the server under test.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="access"/> is null.</exception>
        public RuntimeLoginOperationsSnapshot(RuntimeLoginAccessService access)
        {
            _Access = access ?? throw new ArgumentNullException(nameof(access));
            _Operations = access.Operations;
            _ApiKeyWriter = access.Logins.ApiKeyWriter;
        }

        /// <summary>
        /// Put the captured operations and API key writer back.
        /// </summary>
        public void Restore()
        {
            _Access.Operations = _Operations;
            _Access.Logins.ApiKeyWriter = _ApiKeyWriter;
        }
    }
}
