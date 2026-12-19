namespace Armada.Core.Harbor
{
    using System.Collections.Generic;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// What a Harbor handed to a run and what it could not (AG-8.5), sent once on the <see cref="HarborOutputStreamEnum.Secrets"/>
    /// stream before the process starts. It carries no value.
    /// </summary>
    public class HarborSecretReport
    {
        /// <summary>
        /// The grants that were delivered.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> DeliveredGrantIds { get; set; } = new List<string>();

        /// <summary>
        /// What could not be read on this host.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SecretWithheld> Failed { get; set; } = new List<SecretWithheld>();
    }
}
