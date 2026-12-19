namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What one run was handed, as the texts to look for, and when it ended.
    /// </summary>
    internal sealed class DeliveredSecretRun
    {
        internal HashSet<string> Forms { get; } = new HashSet<string>(StringComparer.Ordinal);

        internal DateTime? EndedUtc { get; set; } = null;
    }
}
