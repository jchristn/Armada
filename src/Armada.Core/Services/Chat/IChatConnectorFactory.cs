namespace Armada.Core.Services.Chat
{
    /// <summary>
    /// Makes the connector of a connection.
    /// </summary>
    public interface IChatConnectorFactory
    {
        /// <summary>
        /// Make a connector. Nothing is opened yet.
        /// </summary>
        /// <param name="context">The connection and its credentials.</param>
        /// <returns>The connector.</returns>
        IChatConnector Create(ChatConnectorContext context);
    }
}
