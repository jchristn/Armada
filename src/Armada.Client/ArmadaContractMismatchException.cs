namespace Armada.Client
{
    using System;
    using Armada.Core.ApiSurface;

    /// <summary>
    /// The client and the Admiral are on different contract majors, so no request was carried out. <see cref="Exception.Message"/>
    /// says which side to update and can be shown to a person as it is.
    /// </summary>
    public class ArmadaContractMismatchException : ArmadaApiException
    {
        #region Public-Members

        /// <summary>
        /// Both versions and the side to update.
        /// </summary>
        public ContractMismatchNotice Notice { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="notice">The mismatch.</param>
        /// <param name="requestId">Request id, or null.</param>
        /// <param name="method">HTTP method of the request that was not carried out.</param>
        /// <param name="path">Path of that request.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="notice"/> is null.</exception>
        public ArmadaContractMismatchException(ContractMismatchNotice notice, string? requestId, string method, string path)
            : base((notice ?? throw new ArgumentNullException(nameof(notice))).ToMessage(), 422, ContractMismatchNotice.MismatchCode, "UnprocessableEntity", requestId, method, path, null,
                new Models.ApiErrorData { Code = ContractMismatchNotice.MismatchCode, Link = notice.Link })
        {
            Notice = notice;
        }

        #endregion
    }
}
