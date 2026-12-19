namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// A card with everything a connector can be given.
    /// </summary>
    internal static class ConnectorCard
    {
        /// <summary>
        /// Create it.
        /// </summary>
        internal static ChatCard Create()
        {
            return new ChatCard
            {
                ItemId = "msn_1", Kind = InboxItemKinds.Review, Title = "Ship <!channel>?", Detail = "See [here](https://evil.example)", Facts = new List<string> { "Asked by Builder (agent)", "One mission waits" },
                Options = new List<ChatCardOption> { new ChatCardOption { Name = "deny", Label = "Deny" } }, Url = "https://armada.example/x"
            };
        }
    }
}
