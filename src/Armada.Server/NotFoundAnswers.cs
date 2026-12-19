namespace Armada.Server
{
    using System;
    using System.Collections.Specialized;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using WatsonWebserver.Core;

    /// <summary>
    /// The one place where REST answers that say "not found" get the id that the request asked for
    /// (<see cref="NotFoundSubject"/>). WebSocket commands run through the REST routes, so this covers them too.
    /// </summary>
    internal static class NotFoundAnswers
    {
        #region Private-Members

        private const int _MaxBodyLength = 1024 * 1024;

        private static readonly AsyncLocal<HttpContextBase?> _Request = new AsyncLocal<HttpContextBase?>();

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Keep the request while its route runs, so that its answer can be completed.
        /// </summary>
        /// <param name="ctx">Request.</param>
        /// <param name="next">The rest of the pipeline.</param>
        /// <returns>Task.</returns>
        internal static async Task MiddlewareAsync(HttpContextBase ctx, Func<Task> next)
        {
            _Request.Value = ctx;
            try
            {
                await next().ConfigureAwait(false);
            }
            finally
            {
                _Request.Value = null;
            }
        }

        /// <summary>
        /// Complete an answer before it is written. Anything but a "not found" error is left as it is.
        /// </summary>
        /// <param name="answer">Answer.</param>
        internal static void Complete(object? answer)
        {
            if (answer is not ApiErrorResponse error || error.Error != ApiResultEnum.NotFound || String.IsNullOrEmpty(error.Message)) return;
            HttpContextBase? ctx = _Request.Value;
            if (ctx == null) return;
            error.Message = NotFoundSubject.Complete(
                error.Message,
                ctx.Request.Url.RawWithoutQuery,
                segment => IsParameter(ctx, segment),
                name => ctx.Request.RetrieveQueryValue(name),
                () => ctx.Request.ContentLength > 0 && ctx.Request.ContentLength <= _MaxBodyLength ? ctx.Request.DataAsString : null);
        }

        #endregion

        #region Private-Methods

        private static bool IsParameter(HttpContextBase ctx, string segment)
        {
            NameValueCollection? parameters = ctx.Request.Url.Parameters;
            return parameters != null && parameters.AllKeys.Any(key => String.Equals(parameters[key], segment, StringComparison.Ordinal));
        }

        #endregion
    }
}
