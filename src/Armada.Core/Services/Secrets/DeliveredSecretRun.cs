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

        // The values themselves, by secret. Commits are searched for them in stricter groups than text is redacted by.
        internal Dictionary<string, HashSet<string>> Values { get; } = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        internal DateTime? EndedUtc { get; set; } = null;
    }
}
