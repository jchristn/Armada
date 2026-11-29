namespace Test.Shared.Infrastructure
{
    using Armada.Core.Models;
    using WatsonWebserver.Core;

    /// <summary>
    /// A REST error body whose Data is a runtime login error detail: { Error, Message, Data: { Code, LoginId, Reason } }.
    /// </summary>
    public class E2eRuntimeLoginErrorBody
    {
        #region Public-Members

        /// <summary>
        /// Result code.
        /// </summary>
        public ApiResultEnum? Error { get; set; } = null;

        /// <summary>
        /// English message.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// Machine-readable detail.
        /// </summary>
        public RuntimeLoginErrorDetail? Data { get; set; } = null;

        #endregion
    }
}
