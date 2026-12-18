namespace Armada.Core.Models
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;

    /// <summary>
    /// What a client tells about a person's act: which client it is, how long the item was open on the screen and whether a
    /// link on its card was followed. Every part is optional, and one that does not read is left out, because an approval is
    /// never refused over a measurement.
    /// </summary>
    public sealed class AttentionSignals
    {
        #region Public-Members

        /// <summary>Query parameter with the client's name.</summary>
        public const string ClientParameter = "attentionClient";

        /// <summary>Query parameter with the milliseconds the item was open on the screen.</summary>
        public const string OpenParameter = "attentionOpenMs";

        /// <summary>Query parameter that says whether a link on the card was followed.</summary>
        public const string LinkParameter = "attentionFollowedLink";

        /// <summary>The client.</summary>
        public AttentionClientEnum Client { get; set; } = AttentionClientEnum.Unknown;

        /// <summary>Milliseconds the item was open on the screen, or null.</summary>
        public long? OpenMs { get; set; } = null;

        /// <summary>Whether a link was followed, or null.</summary>
        public bool? FollowedLink { get; set; } = null;

        #endregion

        #region Private-Members

        private const long _MaxOpenMs = 7L * 24 * 60 * 60 * 1000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the signals of a request.
        /// </summary>
        /// <param name="queryGetter">Reads a query parameter, or null when it is not there.</param>
        /// <param name="userAgent">User-Agent header, which names the client when the query does not.</param>
        /// <returns>The signals.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="queryGetter"/> is null.</exception>
        public static AttentionSignals Read(Func<string, string?> queryGetter, string? userAgent)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            AttentionSignals signals = new AttentionSignals { Client = ClientOf(userAgent) };
            if (EnumNames.TryParse(queryGetter(ClientParameter), true, out AttentionClientEnum client)) signals.Client = client;
            if (Int64.TryParse(queryGetter(OpenParameter), NumberStyles.None, CultureInfo.InvariantCulture, out long open) && open <= _MaxOpenMs) signals.OpenMs = open;
            if (Boolean.TryParse(queryGetter(LinkParameter), out bool followed)) signals.FollowedLink = followed;
            return signals;
        }

        #endregion

        #region Private-Methods

        private static AttentionClientEnum ClientOf(string? userAgent)
        {
            if (String.IsNullOrWhiteSpace(userAgent)) return AttentionClientEnum.Unknown;
            if (userAgent.StartsWith("Armada.Tui", StringComparison.OrdinalIgnoreCase)) return AttentionClientEnum.Tui;
            if (userAgent.StartsWith("Armada.Helm", StringComparison.OrdinalIgnoreCase)) return AttentionClientEnum.Cli;
            if (userAgent.StartsWith("Armada.Harbor", StringComparison.OrdinalIgnoreCase)) return AttentionClientEnum.Harbor;
            if (userAgent.StartsWith("Mozilla/", StringComparison.OrdinalIgnoreCase)) return AttentionClientEnum.Dashboard;
            return AttentionClientEnum.Api;
        }

        #endregion
    }
}
