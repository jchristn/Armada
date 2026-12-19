namespace Armada.Core.Services.Remote
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Whether an employee may send work to a remote employee: it needs <c>ConsultOutside</c> for that employee (AG-4.13).
    /// A person needs nothing more than to see the employee.
    /// </summary>
    public sealed class RemoteConsultCheck
    {
        private readonly AuthorityService _Authority;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="authority">Authority service.</param>
        /// <exception cref="ArgumentNullException">Thrown when authority is null.</exception>
        public RemoteConsultCheck(AuthorityService authority)
        {
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
        }

        /// <summary>
        /// Whether the employee holds ConsultOutside for the remote employee.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">The employee that sends the work.</param>
        /// <param name="remoteEmployeeId">The remote employee.</param>
        /// <param name="lineageId">The lineage of the work, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an id is null.</exception>
        public Task<bool> EmployeeMayAsync(string tenantId, string employeeId, string remoteEmployeeId, string? lineageId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            AuthContext run = new AuthContext { IsAuthenticated = true, TenantId = tenantId, EmployeeId = employeeId, LineageId = lineageId };
            return HoldsAsync(run, remoteEmployeeId, token);
        }

        /// <summary>
        /// Whether a caller may send work to the remote employee: a person may; a run needs ConsultOutside.
        /// </summary>
        /// <param name="caller">The caller.</param>
        /// <param name="remoteEmployeeId">The remote employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public Task<bool> CallerMayAsync(AuthContext caller, string remoteEmployeeId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(caller.EmployeeId) && String.IsNullOrEmpty(caller.MissionId)) return Task.FromResult(true);
            return HoldsAsync(caller, remoteEmployeeId, token);
        }

        private async Task<bool> HoldsAsync(AuthContext run, string remoteEmployeeId, CancellationToken token)
        {
            AuthorityActor actor = await _Authority.ReadActorAsync(run, null, token).ConfigureAwait(false);
            if (actor.Employee == null) return false;
            List<AuthorityDemand> demands = new List<AuthorityDemand> { new AuthorityDemand(AuthorityKindEnum.ConsultOutside).With(AuthorityScopeKindEnum.RemoteEmployee, remoteEmployeeId) };
            return await _Authority.HoldsAsync(run, actor, demands, token).ConfigureAwait(false);
        }
    }
}
