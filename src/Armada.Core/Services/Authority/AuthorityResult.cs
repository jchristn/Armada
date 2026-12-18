namespace Armada.Core.Services.Authority
{
    using Armada.Core.Enums;

    /// <summary>
    /// What a change to authority or to lent approvals returned.
    /// </summary>
    /// <typeparam name="T">Type of the value.</typeparam>
    public sealed class AuthorityResult<T> where T : class
    {
        /// <summary>
        /// Outcome.
        /// </summary>
        public EmployeeWriteStatusEnum Status { get; private set; } = EmployeeWriteStatusEnum.Ok;

        /// <summary>
        /// The value, or null when refused.
        /// </summary>
        public T? Value { get; private set; } = null;

        /// <summary>
        /// Why it was refused.
        /// </summary>
        public string Message { get; private set; } = "";

        /// <summary>
        /// Stable code of the refusal, such as AuthorityRequired, or null.
        /// </summary>
        public string? Code { get; private set; } = null;

        /// <summary>
        /// A result that worked.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result.</returns>
        public static AuthorityResult<T> Success(T value)
        {
            return new AuthorityResult<T> { Value = value };
        }

        internal static AuthorityResult<T> Fail(EmployeeWriteStatusEnum status, string message, string? code = null)
        {
            return new AuthorityResult<T> { Status = status, Message = message, Code = code };
        }
    }
}
