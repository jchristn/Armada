namespace Armada.Onboarding.Admiral
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// The Admirals the service works with, by id. Thread-safe after construction.
    /// </summary>
    public class AdmiralRegistry
    {
        /// <summary>
        /// Admiral new sign-ups are placed on.
        /// </summary>
        public IAdmiralGateway Default { get; }

        /// <summary>
        /// Every Admiral.
        /// </summary>
        public IReadOnlyList<IAdmiralGateway> All
        {
            get { return _Gateways.Values.ToList(); }
        }

        private readonly Dictionary<string, IAdmiralGateway> _Gateways = new Dictionary<string, IAdmiralGateway>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="gateways">Gateways; the first is the default unless <paramref name="defaultId"/> names another.</param>
        /// <param name="defaultId">Default Admiral id, or null for the first.</param>
        /// <exception cref="ArgumentException">The list is null or empty.</exception>
        public AdmiralRegistry(IEnumerable<IAdmiralGateway> gateways, string? defaultId = null)
        {
            List<IAdmiralGateway> list = gateways?.ToList() ?? new List<IAdmiralGateway>();
            if (list.Count == 0) throw new ArgumentException("At least one Admiral gateway is required.", nameof(gateways));
            foreach (IAdmiralGateway gateway in list) _Gateways[gateway.AdmiralId] = gateway;
            Default = (defaultId != null && _Gateways.ContainsKey(defaultId)) ? _Gateways[defaultId] : list[0];
        }

        /// <summary>
        /// Gateway for an Admiral id.
        /// </summary>
        /// <param name="admiralId">Admiral id.</param>
        /// <returns>Gateway.</returns>
        /// <exception cref="KeyNotFoundException">No such Admiral is configured.</exception>
        public IAdmiralGateway Get(string? admiralId)
        {
            if (!String.IsNullOrEmpty(admiralId) && _Gateways.TryGetValue(admiralId, out IAdmiralGateway? gateway)) return gateway;
            if (String.IsNullOrEmpty(admiralId)) return Default;
            throw new KeyNotFoundException("Admiral " + admiralId + " is not configured.");
        }
    }
}
