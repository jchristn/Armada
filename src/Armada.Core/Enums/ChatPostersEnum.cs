namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who may post through a channel link. Both are people who linked their chat account.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatPostersEnum
    {
        /// <summary>
        /// Every linked person who may talk to what the channel is tied to.
        /// </summary>
        LinkedPeople,

        /// <summary>
        /// Only the linked people the link names.
        /// </summary>
        NamedPeople
    }
}
