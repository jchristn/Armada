namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who can see a repository that Armada creates.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RepositoryVisibilityEnum
    {
        /// <summary>
        /// Only the account and the people it adds.
        /// </summary>
        Private,

        /// <summary>
        /// Members of the organization that owns it (GitHub organizations on an enterprise plan).
        /// </summary>
        Internal,

        /// <summary>
        /// Anyone. An employee creates one only under an authority item that names this visibility.
        /// </summary>
        Public
    }
}
