namespace Armada.Core.Services.Publishing
{
    using System.Collections.Generic;

    /// <summary>
    /// The services of a compose file.
    /// </summary>
    internal sealed class ComposeFile
    {
        public Dictionary<string, ComposeService?>? Services { get; set; } = null;
    }
}
