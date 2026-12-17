namespace Armada.Server.WebSocket
{
    using System;

    /// <summary>
    /// A REST route that has no WebSocket command, with the reason.
    /// </summary>
    public sealed class WebSocketRouteException
    {
        #region Public-Members

        /// <summary>
        /// The route as "METHOD template".
        /// </summary>
        public string Route { get; }

        /// <summary>
        /// Why it has no command.
        /// </summary>
        public string Reason { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">The route as "METHOD template".</param>
        /// <param name="reason">Why it has no command.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public WebSocketRouteException(string route, string reason)
        {
            if (String.IsNullOrEmpty(route)) throw new ArgumentNullException(nameof(route));
            if (String.IsNullOrEmpty(reason)) throw new ArgumentNullException(nameof(reason));
            Route = route;
            Reason = reason;
        }

        #endregion
    }
}
