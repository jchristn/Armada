namespace Armada.Helm.Commands
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Why <c>armada doctor</c> skipped a check that asks the Admiral, and what to do about it.
    /// </summary>
    internal static class DoctorSkip
    {
        /// <summary>
        /// The reason in one clause.
        /// </summary>
        /// <param name="failure">What the request failed with, or null when the Admiral answered without the facts.</param>
        /// <returns>The reason.</returns>
        internal static string Reason(Exception? failure)
        {
            if (failure is AdmiralTargetException { ErrorCode: AdmiralTargetErrorEnum.Unauthorized }) return "you are not signed in to this Admiral; run: armada login";
            if (failure is AdmiralTargetException { ErrorCode: AdmiralTargetErrorEnum.Forbidden }) return "your user may not read this";
            if (failure == null || failure is HttpRequestException { StatusCode: HttpStatusCode.NotFound }) return "this Admiral is older than this check";
            if (failure is HttpRequestException { StatusCode: null } || failure is TaskCanceledException || failure is AdmiralTargetException) return "the Admiral could not be asked";
            return "the Admiral did not answer it";
        }
    }
}
