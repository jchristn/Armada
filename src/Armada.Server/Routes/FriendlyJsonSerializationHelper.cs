namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using WatsonWebserver.Core;
    using Armada.Core.Services;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Wraps the Admiral's JSON serializer so a request body that does not bind (on every typed route, before any handler
    /// runs) fails with a message naming the field and what it accepts, never a .NET type name.
    /// </summary>
    public sealed class FriendlyJsonSerializationHelper : ISerializationHelper
    {
        #region Private-Members

        private readonly ISerializationHelper _Inner;

        #endregion

        #region Constructors-and-Factories

        /// <summary>Wrap a serializer.</summary>
        /// <param name="inner">The serializer that does the work.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="inner"/> is null.</exception>
        public FriendlyJsonSerializationHelper(ISerializationHelper inner)
        {
            _Inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        #endregion

        #region Public-Methods

        /// <summary>Deserialize, describing a binding failure in user terms.</summary>
        /// <typeparam name="T">Type.</typeparam>
        /// <param name="json">JSON text.</param>
        /// <returns>Instance.</returns>
        /// <exception cref="WebserverException">Thrown as a 400 with <see cref="JsonValueError"/> data when the body does not
        /// bind, and as a 400 with the setter's message when a model setter refuses a value.</exception>
        public T DeserializeJson<T>(string json)
        {
            try
            {
                return _Inner.DeserializeJson<T>(json);
            }
            catch (JsonException error)
            {
                JsonValueError described = JsonValueErrorTranslator.Describe(error);
                WebserverException badRequest = new WebserverException(ApiResultEnum.BadRequest, described.Message, error);
                badRequest.Data = described;
                throw badRequest;
            }
            catch (ArgumentException invalid)
            {
                // A model setter refused the value (for example a settings member validated in its setter): the body is
                // well formed but the value is not acceptable, which is the caller's error, not a server fault.
                throw new WebserverException(ApiResultEnum.BadRequest, UserFacingExceptionMessage.For(invalid), invalid);
            }
        }

        /// <summary>Serialize.</summary>
        /// <param name="obj">Object.</param>
        /// <param name="pretty">Pretty print.</param>
        /// <returns>JSON text.</returns>
        public string SerializeJson(object obj, bool pretty = true)
        {
            NotFoundAnswers.Complete(obj);
            // The reply of a route that serves a WebSocket command is written in the socket's JSON form.
            if (WebSocketJson.ServesCommand) return JsonSerializer.Serialize(obj, WebSocketJson.Options);
            return _Inner.SerializeJson(obj, pretty);
        }

        #endregion
    }
}
