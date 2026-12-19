namespace Armada.Onboarding.Database.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Staff accounts.
    /// </summary>
    public interface IStaffUserMethods
    {
        /// <summary>
        /// Insert a staff user.
        /// </summary>
        /// <param name="user">Staff user.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The staff user.</returns>
        Task<StaffUser> CreateAsync(StaffUser user, CancellationToken token = default);

        /// <summary>
        /// Insert a staff user unless one with the email exists, for replicas that start together.
        /// </summary>
        /// <param name="user">Staff user.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when this call inserted it.</returns>
        Task<bool> CreateIfAbsentAsync(StaffUser user, CancellationToken token = default);

        /// <summary>
        /// Read by id.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Staff user or null.</returns>
        Task<StaffUser?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read by email.
        /// </summary>
        /// <param name="email">Lowercased email.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Staff user or null.</returns>
        Task<StaffUser?> ReadByEmailAsync(string email, CancellationToken token = default);

        /// <summary>
        /// Number of staff users.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Count.</returns>
        Task<long> CountAsync(CancellationToken token = default);

        /// <summary>
        /// Update a staff user.
        /// </summary>
        /// <param name="user">Staff user.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The staff user.</returns>
        Task<StaffUser> UpdateAsync(StaffUser user, CancellationToken token = default);
    }
}
