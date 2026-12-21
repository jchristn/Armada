namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Organization manifest API calls (<c>/api/v1/organization/manifest</c>): export the organization as YAML, preview and
    /// apply a manifest, and list and revert applies.
    /// </summary>
    public sealed class ManifestClient
    {
        #region Private-Members

        private const string Root = "/api/v1/organization/manifest";
        private const string CompanyRoot = "/api/v1/organization/company-structure";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ManifestClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// GET /api/v1/organization/manifest: the employees the caller may see, or the subtree below one, as a manifest.
        /// </summary>
        /// <param name="employeeId">Employee id or name at the top, or null for everyone.</param>
        /// <param name="name">Name written in the manifest, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The manifest text with what it leaves out.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("exportManifest")]
        public Task<ManifestExport?> ExportAsync(string? employeeId = null, string? name = null, CancellationToken token = default)
        {
            List<string> parts = new List<string>();
            if (!String.IsNullOrWhiteSpace(employeeId)) parts.Add("employeeId=" + ArmadaQueryString.Escape(employeeId));
            if (!String.IsNullOrWhiteSpace(name)) parts.Add("name=" + ArmadaQueryString.Escape(name));
            return _Transport.GetAsync<ManifestExport>(Root + (parts.Count > 0 ? "?" + String.Join("&", parts) : ""), null, token);
        }

        /// <summary>
        /// POST /api/v1/organization/manifest/apply/preview: what applying the manifest would do, or why it does not validate.
        /// </summary>
        /// <param name="request">The manifest and how to apply it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("previewManifest")]
        public Task<ManifestPlan?> PreviewAsync(ManifestApplyRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<ManifestPlan>(Root + "/apply/preview", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/organization/manifest/apply: apply a manifest. A manifest that does not validate is a 400 with Data.Code
        /// ManifestInvalid and each error with its line.
        /// </summary>
        /// <param name="request">The manifest and how to apply it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record of the apply, with the setup checklist.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("applyManifest")]
        public Task<ManifestApply?> ApplyAsync(ManifestApplyRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<ManifestApply>(Root + "/apply", request, null, token);
        }

        /// <summary>
        /// GET /api/v1/organization/company-structure: what reorganizing the built-in employees into the company structure
        /// would change, and the Needs You item that asked about it.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan. No steps means the tenant has it already.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("previewCompanyStructure")]
        public Task<CompanyReorganizationPlan?> PreviewCompanyStructureAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<CompanyReorganizationPlan>(CompanyRoot, null, token);
        }

        /// <summary>
        /// POST /api/v1/organization/company-structure/adopt: reorganize the built-in employees into the company structure, in
        /// place. A signed-in tenant administrator only; a freeze on the tenant is a 409.
        /// </summary>
        /// <param name="request">DryRun and Reason, or null to apply.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan, with what became of each step.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("adoptCompanyStructure")]
        public Task<CompanyReorganizationPlan?> AdoptCompanyStructureAsync(CompanyReorganizationRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<CompanyReorganizationPlan>(CompanyRoot + "/adopt", request ?? new CompanyReorganizationRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/organization/manifest/applies/enumerate: one page of applies, newest first.
        /// </summary>
        /// <param name="query">Paging and created-time filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateManifestApplies")]
        public Task<EnumerationResult<ManifestApply>?> EnumerateAppliesAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<ManifestApply>>(Root + "/applies/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/organization/manifest/applies/{id}: an apply with each step and the setup checklist.
        /// </summary>
        /// <param name="id">Apply id (mfa_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The apply.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getManifestApply")]
        public Task<ManifestApply?> GetApplyAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<ManifestApply>(Root + "/applies/" + ArmadaQueryString.Escape(id), null, token);
        }

        /// <summary>
        /// POST /api/v1/organization/manifest/applies/{id}/revert: undo the steps of an apply, last first. A signed-in person only.
        /// </summary>
        /// <param name="id">Apply id (mfa_ prefix).</param>
        /// <param name="request">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The apply, with what the revert did to each step.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("revertManifest")]
        public Task<ManifestApply?> RevertAsync(string id, ManifestRevertRequest? request = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.PostAsync<ManifestApply>(Root + "/applies/" + ArmadaQueryString.Escape(id) + "/revert", request ?? new ManifestRevertRequest(), null, token);
        }

        #endregion
    }
}
