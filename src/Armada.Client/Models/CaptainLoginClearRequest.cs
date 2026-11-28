namespace Armada.Client.Models
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Body of the captain update that unbinds a captain from its runtime login: <c>{"LoginId": null}</c>. The client
    /// otherwise drops null members, and the server's update keeps every member a body omits, so an explicit null is the
    /// only way to return a captain to its host default login over PUT. Only LoginId is sent.
    /// </summary>
    public class CaptainLoginClearRequest
    {
        #region Public-Members

        /// <summary>
        /// Always null and always serialized, so the update clears the captain's login.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public string? LoginId { get; } = null;

        #endregion
    }
}
