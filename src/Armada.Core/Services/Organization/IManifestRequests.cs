namespace Armada.Core.Services.Organization
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Files the steps of a manifest apply that an employee may not do itself as one request in Needs You, which a person
    /// approves, edits or denies. Approving it applies the same manifest, limited to those employees, as that person.
    /// </summary>
    public interface IManifestRequests
    {
        /// <summary>
        /// File the request.
        /// </summary>
        /// <param name="caller">The run of the employee that applied the manifest.</param>
        /// <param name="request">The apply, with Only set to the employees whose steps wait.</param>
        /// <param name="summary">What the request asks for, in plain words.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The id of the proposal, or null when none could be filed.</returns>
        Task<string?> FileAsync(AuthContext caller, ManifestApplyRequest request, string summary, CancellationToken token = default);
    }
}
