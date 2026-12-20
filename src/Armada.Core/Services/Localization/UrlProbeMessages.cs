namespace Armada.Core.Services.Localization
{
    /// <summary>
    /// The sentences <see cref="Armada.Core.Connectivity.UrlProbe"/> writes for each step and the summary of a URL test. Each is
    /// a phrase key of the shared catalog and one of <see cref="ServerMessages.Templates"/>, so the Harbor app words a
    /// step in its language. Values (hosts, ports, status lines, error text from the operating system) are filled after.
    /// </summary>
    public static class UrlProbeMessages
    {
        #region Public-Members

        /// <summary>No URL entered.</summary>
        public const string NoUrl = "No URL was entered";

        /// <summary>Not a complete URL.</summary>
        public const string Incomplete = "\"{{url}}\" is not a complete URL; it needs a scheme and a host, for example http://host:7890";

        /// <summary>A scheme the probe cannot test.</summary>
        public const string UnsupportedScheme = "{{scheme}} URLs cannot be tested; use http, https, ws, or wss";

        /// <summary>What the probe will reach.</summary>
        public const string Target = "{{kind}} to {{host}} port {{port}}, path {{path}}";

        /// <summary>What the probe will reach, over TLS.</summary>
        public const string TargetTls = "{{kind}} over TLS to {{host}} port {{port}}, path {{path}}";

        /// <summary>What the probe will reach, credentials in the URL left out.</summary>
        public const string TargetNoCredentials = "{{kind}} to {{host}} port {{port}}, path {{path}}; the user name and password in the URL are not sent";

        /// <summary>What the probe will reach over TLS, credentials in the URL left out.</summary>
        public const string TargetTlsNoCredentials = "{{kind}} over TLS to {{host}} port {{port}}, path {{path}}; the user name and password in the URL are not sent";

        /// <summary>DNS skipped for an IP address.</summary>
        public const string IpAddress = "{{host}} is an IP address; no lookup needed";

        /// <summary>The host name has no address.</summary>
        public const string NoAddresses = "The host name {{host}} did not resolve to any address";

        /// <summary>The host name resolved.</summary>
        public const string Resolved = "{{host}} resolved to {{addresses}}";

        /// <summary>The host name resolved to more than four addresses.</summary>
        public const string ResolvedMore = "{{host}} resolved to {{addresses}} and {{more}} more";

        /// <summary>The lookup failed.</summary>
        public const string NotResolved = "The host name {{host}} did not resolve: {{error}}";

        /// <summary>TCP connected.</summary>
        public const string Connected = "Connected to {{endpoint}}";

        /// <summary>Connection refused.</summary>
        public const string Refused = "Connection refused by {{host}} port {{port}}: the host is up, but nothing is listening on that port";

        /// <summary>Connecting timed out.</summary>
        public const string ConnectTimedOut = "Connecting to {{host}} port {{port}} timed out: a firewall may be dropping the connection, or the host is down";

        /// <summary>The host cannot be reached.</summary>
        public const string Unreachable = "{{host}} port {{port}} cannot be reached from this computer ({{error}})";

        /// <summary>Connecting failed for another reason.</summary>
        public const string ConnectFailed = "Could not connect to {{host}} port {{port}}: {{error}}";

        /// <summary>The server closed the connection.</summary>
        public const string ServerClosed = "The server closed the connection: {{error}}";

        /// <summary>Another network error.</summary>
        public const string NetworkError = "Network error: {{error}}";

        /// <summary>The connection failed while reading or writing.</summary>
        public const string ConnectionFailed = "The connection failed: {{error}}";

        /// <summary>TLS skipped for a plain scheme.</summary>
        public const string TlsNotUsed = "Not used for {{scheme}}://";

        /// <summary>TLS negotiated, with the certificate.</summary>
        public const string TlsCertificate = "{{protocol}}; certificate for {{name}}, issued by {{issuer}}, valid until {{date}}";

        /// <summary>No server certificate.</summary>
        public const string NoCertificate = "The server sent no TLS certificate";

        /// <summary>The certificate names another host.</summary>
        public const string NameMismatch = "The server's certificate is not for {{host}}";

        /// <summary>The certificate is not trusted.</summary>
        public const string Untrusted = "The server's certificate is not trusted by this computer (self-signed, expired, or from an unknown issuer)";

        /// <summary>TLS failed.</summary>
        public const string TlsFailed = "TLS negotiation failed: {{error}}";

        /// <summary>TLS failed, perhaps on a plain port.</summary>
        public const string NotTlsPort = "TLS negotiation failed: {{error}}. Is this a TLS port? Try http:// or ws:// if the server does not use TLS";

        /// <summary>Closed without an answer, over TLS.</summary>
        public const string NoAnswer = "The server accepted the connection but closed it without answering";

        /// <summary>Closed without an answer, on a plain scheme.</summary>
        public const string NoAnswerPlain = "The server accepted the connection but closed it without answering. If it expects TLS, use https:// or wss://";

        /// <summary>Not an HTTP answer, over TLS.</summary>
        public const string NotHttp = "The server answered, but not with HTTP";

        /// <summary>Not an HTTP answer, on a plain scheme.</summary>
        public const string NotHttpPlain = "The server answered, but not with HTTP. If it expects TLS, use https:// or wss://";

        /// <summary>HTTP asks for credentials.</summary>
        public const string HttpCredentials = "HTTP {{status}}: the server is reachable and asks for credentials; none were sent";

        /// <summary>HTTP redirects.</summary>
        public const string HttpRedirect = "HTTP {{status}} (redirects to {{location}}, not followed)";

        /// <summary>HTTP error status.</summary>
        public const string HttpError = "The server is reachable but answered HTTP {{status}}";

        /// <summary>HTTP not found.</summary>
        public const string HttpNotFound = "The server is reachable but answered HTTP {{status}}; check the path";

        /// <summary>Wrong WebSocket accept header.</summary>
        public const string BadAccept = "The server answered 101 but its Sec-WebSocket-Accept is wrong, so this is not a working WebSocket endpoint";

        /// <summary>WebSocket upgrade accepted.</summary>
        public const string Upgraded = "WebSocket upgrade accepted (HTTP {{status}}); the probe then closed the connection";

        /// <summary>WebSocket asks for credentials.</summary>
        public const string WebSocketCredentials = "HTTP {{status}}: the WebSocket endpoint is reachable and asks for credentials before upgrading; none were sent";

        /// <summary>WebSocket upgrade refused.</summary>
        public const string NotUpgraded = "The server is reachable but answered HTTP {{status}} instead of upgrading to a WebSocket";

        /// <summary>WebSocket upgrade refused, not found.</summary>
        public const string NotUpgradedNotFound = "The server is reachable but answered HTTP {{status}} instead of upgrading to a WebSocket; check the path";

        /// <summary>The person cancelled.</summary>
        public const string Cancelled = "Cancelled";

        /// <summary>Timed out resolving.</summary>
        public const string TimedOutResolving = "No answer within {{ms}} ms (resolving the host name)";

        /// <summary>Timed out connecting.</summary>
        public const string TimedOutConnecting = "No answer within {{ms}} ms (connecting)";

        /// <summary>Timed out negotiating TLS.</summary>
        public const string TimedOutTls = "No answer within {{ms}} ms (negotiating TLS)";

        /// <summary>Timed out waiting for the upgrade.</summary>
        public const string TimedOutUpgrade = "No answer within {{ms}} ms (waiting for the WebSocket upgrade)";

        /// <summary>Timed out waiting for HTTP.</summary>
        public const string TimedOutHttp = "No answer within {{ms}} ms (waiting for the HTTP response)";

        /// <summary>Success summary.</summary>
        public const string Reachable = "Reachable in {{ms}} ms";

        /// <summary>Success summary with the last step.</summary>
        public const string ReachableDetail = "Reachable in {{ms}} ms: {{detail}}";

        #endregion
    }
}
