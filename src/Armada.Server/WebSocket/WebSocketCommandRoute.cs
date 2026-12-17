namespace Armada.Server.WebSocket
{
    using System;

    /// <summary>
    /// Another route a command reaches, chosen by the id it is given: <c>blackbox.get</c> reads an entry, and the current
    /// entry of a mission or a voyage when the id is theirs.
    /// </summary>
    public sealed class WebSocketCommandRoute
    {
        #region Public-Members

        /// <summary>
        /// Id prefix that selects this route.
        /// </summary>
        public string IdPrefix { get; }

        /// <summary>
        /// Field of the message's data that selects this route and fills its id.
        /// </summary>
        public string DataField { get; }

        /// <summary>
        /// Route template.
        /// </summary>
        public string Route { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="idPrefix">Id prefix.</param>
        /// <param name="dataField">Field of the data.</param>
        /// <param name="route">Route template.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public WebSocketCommandRoute(string idPrefix, string dataField, string route)
        {
            if (String.IsNullOrEmpty(idPrefix)) throw new ArgumentNullException(nameof(idPrefix));
            if (String.IsNullOrEmpty(dataField)) throw new ArgumentNullException(nameof(dataField));
            if (String.IsNullOrEmpty(route)) throw new ArgumentNullException(nameof(route));
            IdPrefix = idPrefix;
            DataField = dataField;
            Route = route;
        }

        #endregion
    }
}
