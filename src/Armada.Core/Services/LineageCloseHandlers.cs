namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Tells several handlers, in order, that a lineage closed. One that fails is logged and does not stop the next.
    /// </summary>
    public sealed class LineageCloseHandlers : ILineageCloseHandler
    {
        private readonly string _Header = "[LineageCloseHandlers] ";
        private readonly LoggingModule _Logging;
        private readonly List<ILineageCloseHandler> _Handlers;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging.</param>
        /// <param name="handlers">The handlers, in the order they are told.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public LineageCloseHandlers(LoggingModule logging, params ILineageCloseHandler[] handlers)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            ArgumentNullException.ThrowIfNull(handlers);
            _Handlers = handlers.ToList();
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">lineage is null.</exception>
        public async Task LineageClosedAsync(Lineage lineage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            foreach (ILineageCloseHandler handler in _Handlers)
            {
                try
                {
                    await handler.LineageClosedAsync(lineage, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + handler.GetType().Name + " after closing lineage " + lineage.Id + ": " + ex.Message);
                }
            }
        }
    }
}
