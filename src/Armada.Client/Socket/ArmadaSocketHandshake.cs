namespace Armada.Client.Socket
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using Armada.Core;

    /// <summary>
    /// What a connection attempt of <see cref="ArmadaSocket"/> sends: the address, the request headers and the offered
    /// subprotocols. The credential travels as a subprotocol, so it stays out of the address and of logs.
    /// </summary>
    public sealed class ArmadaSocketHandshake
    {
        #region Public-Members

        /// <summary>
        /// Socket address.
        /// </summary>
        public Uri Uri { get; }

        /// <summary>
        /// Request headers.
        /// </summary>
        public IReadOnlyDictionary<string, string> Headers { get; }

        /// <summary>
        /// Subprotocols to offer.
        /// </summary>
        public IReadOnlyList<string> Subprotocols { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="baseUrl">Admiral REST base URL.</param>
        /// <param name="credential">Session token or other credential, or null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="baseUrl"/> is not an absolute URL.</exception>
        public ArmadaSocketHandshake(string baseUrl, string? credential)
        {
            Uri = ArmadaSocket.BuildSocketUri(baseUrl);
            Headers = new Dictionary<string, string> { { Constants.ContractHeader, Constants.ContractVersion } };
            List<string> subprotocols = new List<string>();
            if (!String.IsNullOrEmpty(credential))
            {
                subprotocols.Add("armada");
                subprotocols.Add("armada-token." + Convert.ToBase64String(Encoding.UTF8.GetBytes(credential)).TrimEnd('=').Replace('+', '-').Replace('/', '_'));
            }

            Subprotocols = subprotocols;
        }

        #endregion
    }
}
