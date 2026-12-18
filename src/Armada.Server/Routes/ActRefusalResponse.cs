namespace Armada.Server.Routes
{
    using System;
    using Armada.Core.Models;
    using WatsonWebserver.Core;

    /// <summary>
    /// Answers a refused act: the status, and an error whose Data holds the registered code.
    /// </summary>
    public static class ActRefusalResponse
    {
        /// <summary>
        /// Set the status of the response and build its body.
        /// </summary>
        /// <param name="ctx">Request context.</param>
        /// <param name="refusal">Why the act was refused.</param>
        /// <param name="statusCode">HTTP status.</param>
        /// <returns>The body.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public static ApiErrorResponse For(HttpContextBase ctx, ActRefusal refusal, int statusCode = 403)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (refusal == null) throw new ArgumentNullException(nameof(refusal));
            ctx.Response.StatusCode = statusCode;
            return new ApiErrorResponse
            {
                Error = statusCode == 403 ? ApiResultEnum.Forbidden : ApiResultEnum.Conflict,
                Message = refusal.Message,
                Data = refusal
            };
        }
    }
}
