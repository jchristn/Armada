namespace Armada.Client
{
    using System;
    using Armada.Client.Models;

    /// <summary>
    /// Raised when an act needs fresh proof that the person is present (the code <c>ElevationRequired</c>). Call
    /// <see cref="AuthClient.ElevateAsync"/> with the password and retry, or set <see cref="ArmadaClientOptions.AskPassword"/>
    /// so that the client asks and retries by itself.
    /// </summary>
    public class ArmadaElevationRequiredException : ArmadaApiException
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">The server's message.</param>
        /// <param name="statusCode">HTTP status, normally 403.</param>
        /// <param name="errorName">The server's error name, or null.</param>
        /// <param name="requestId">Request id.</param>
        /// <param name="method">HTTP method.</param>
        /// <param name="path">Request path.</param>
        /// <param name="responseBody">Raw response body, or null.</param>
        /// <param name="data">Structured error data, or null.</param>
        public ArmadaElevationRequiredException(string message, int statusCode, string? errorName, string? requestId, string method, string path, string? responseBody, ApiErrorData? data)
            : base(message, statusCode, Armada.Core.Models.ActRefusal.ElevationRequired, errorName, requestId, method, path, responseBody, data)
        {
        }
    }
}
