namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a process is handed, and what it is not and why (AG-8.5). It holds names and no value.
    /// </summary>
    public class SecretDeliveryPlan
    {
        #region Public-Members

        /// <summary>
        /// The run it was made for.
        /// </summary>
        public SecretRun Run { get; set; } = new SecretRun();

        /// <summary>
        /// What the process gets.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SecretDelivery> Deliveries { get; set; } = new List<SecretDelivery>();

        /// <summary>
        /// What an Armada tool may use for the run. The process does not get it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SecretDelivery> Brokered { get; set; } = new List<SecretDelivery>();

        /// <summary>
        /// What it does not get.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SecretWithheld> Withheld { get; set; } = new List<SecretWithheld>();

        #endregion
    }
}
