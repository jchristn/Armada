namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// One declared WebSocket command: its name, the REST route it maps to, and how a message fills that route. The rule is
    /// the same for every command: <c>id</c> fills the first parameter of the path and <c>path</c> fills parameters by name;
    /// <c>query</c> is the query string, or the body of a list route; <c>data</c> is the body. <see cref="ToBody"/>,
    /// <see cref="ToQuery"/> and <see cref="IdField"/> name the message fields of 1.8.0 a command accepts beside these.
    /// </summary>
    public sealed class WebSocketCommandDescriptor
    {
        #region Public-Members

        /// <summary>
        /// Command name (the message's action).
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Heading the reference lists the command under.
        /// </summary>
        public string Area { get; }

        /// <summary>
        /// HTTP method of the route, or null when the command has no route.
        /// </summary>
        public string? Method { get; private set; }

        /// <summary>
        /// Route template, or null when the command has no route of its own (<c>enumerate</c> reaches the routes of its
        /// types).
        /// </summary>
        public string? Route { get; private set; }

        /// <summary>
        /// Whether the route lists a collection, so the message's query is its body.
        /// </summary>
        public bool IsList { get; private set; }

        /// <summary>
        /// Why the command has no route; null for a command that has one.
        /// </summary>
        public string? NoRouteReason { get; private set; }

        /// <summary>
        /// Message field that fills the first path parameter when <c>id</c> is absent, or null.
        /// </summary>
        public string? IdField { get; private set; }

        /// <summary>
        /// Message fields copied into the body.
        /// </summary>
        public IReadOnlyList<string> ToBody { get; private set; } = new List<string>();

        /// <summary>
        /// Message fields copied into the query string.
        /// </summary>
        public IReadOnlyList<string> ToQuery { get; private set; } = new List<string>();

        /// <summary>
        /// Other routes the id selects.
        /// </summary>
        public IReadOnlyList<WebSocketCommandRoute> Alternates { get; private set; } = new List<WebSocketCommandRoute>();

        /// <summary>
        /// Names of the path parameters, in order.
        /// </summary>
        public IReadOnlyList<string> PathParameters
        {
            get { return ParametersOf(Route); }
        }

        #endregion

        #region Constructors-and-Factories

        private WebSocketCommandDescriptor(string area, string name)
        {
            if (String.IsNullOrEmpty(area)) throw new ArgumentNullException(nameof(area));
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            Area = area;
            Name = name;
        }

        /// <summary>
        /// A command that calls one route.
        /// </summary>
        /// <param name="area">Heading in the reference.</param>
        /// <param name="name">Command name.</param>
        /// <param name="method">HTTP method.</param>
        /// <param name="route">Route template.</param>
        /// <returns>Descriptor.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public static WebSocketCommandDescriptor ForRoute(string area, string name, string method, string route)
        {
            if (String.IsNullOrEmpty(method)) throw new ArgumentNullException(nameof(method));
            if (String.IsNullOrEmpty(route)) throw new ArgumentNullException(nameof(route));
            return new WebSocketCommandDescriptor(area, name) { Method = method, Route = route };
        }

        /// <summary>
        /// A command that reads a collection through its list route.
        /// </summary>
        /// <param name="area">Heading in the reference.</param>
        /// <param name="name">Command name.</param>
        /// <param name="route">List route template (POST).</param>
        /// <returns>Descriptor.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public static WebSocketCommandDescriptor ForList(string area, string name, string route)
        {
            WebSocketCommandDescriptor descriptor = ForRoute(area, name, "POST", route);
            descriptor.IsList = true;
            return descriptor;
        }

        /// <summary>
        /// A command with no route of its own.
        /// </summary>
        /// <param name="area">Heading in the reference.</param>
        /// <param name="name">Command name.</param>
        /// <param name="reason">Why it has none.</param>
        /// <returns>Descriptor.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public static WebSocketCommandDescriptor WithoutRoute(string area, string name, string reason)
        {
            if (String.IsNullOrEmpty(reason)) throw new ArgumentNullException(nameof(reason));
            return new WebSocketCommandDescriptor(area, name) { NoRouteReason = reason };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The parameter names of a route template, in order.
        /// </summary>
        /// <param name="route">Route template, or null.</param>
        /// <returns>Names.</returns>
        public static IReadOnlyList<string> ParametersOf(string? route)
        {
            if (String.IsNullOrEmpty(route)) return new List<string>();
            return route.Split('/').Where(s => s.Length > 2 && s[0] == '{' && s[s.Length - 1] == '}').Select(s => s.Substring(1, s.Length - 2)).ToList();
        }

        /// <summary>
        /// Let a message field fill the first path parameter when <c>id</c> is absent.
        /// </summary>
        /// <param name="field">Message field.</param>
        /// <returns>This descriptor.</returns>
        public WebSocketCommandDescriptor IdFrom(string field)
        {
            IdField = field;
            return this;
        }

        /// <summary>
        /// Copy message fields into the body.
        /// </summary>
        /// <param name="fields">Message fields.</param>
        /// <returns>This descriptor.</returns>
        public WebSocketCommandDescriptor BodyFrom(params string[] fields)
        {
            ToBody = fields;
            return this;
        }

        /// <summary>
        /// Copy message fields into the query string.
        /// </summary>
        /// <param name="fields">Message fields.</param>
        /// <returns>This descriptor.</returns>
        public WebSocketCommandDescriptor QueryFrom(params string[] fields)
        {
            ToQuery = fields;
            return this;
        }

        /// <summary>
        /// Add routes the id selects.
        /// </summary>
        /// <param name="routes">Routes.</param>
        /// <returns>This descriptor.</returns>
        public WebSocketCommandDescriptor Or(params WebSocketCommandRoute[] routes)
        {
            Alternates = routes;
            return this;
        }

        #endregion
    }
}
