namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Employee templates and the template library (AG-3.2).
    /// </summary>
    public sealed class EmployeeTemplatesClient
    {
        #region Private-Members

        private const string Root = "/api/v1/employee-templates";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal EmployeeTemplatesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Store a template (tenant admin).
        /// </summary>
        /// <param name="request">The template.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        [DashboardExport("createEmployeeTemplate")]
        public Task<EmployeeTemplate?> CreateAsync(EmployeeTemplateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<EmployeeTemplate>(Root, request, null, token);
        }

        /// <summary>
        /// One page of templates: the built-in ones first, then the tenant's own.
        /// </summary>
        /// <param name="query">Paging and filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        [DashboardExport("enumerateEmployeeTemplates")]
        public Task<EnumerationResult<EmployeeTemplate>?> EnumerateAsync(EmployeeTemplateEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<EmployeeTemplate>>(Root + "/enumerate", query ?? new EmployeeTemplateEnumerateRequest(), null, token);
        }

        /// <summary>
        /// One template by id or name.
        /// </summary>
        /// <param name="idOrName">Template id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template.</returns>
        /// <exception cref="ArgumentException">Thrown when idOrName is null or empty.</exception>
        [DashboardExport("getEmployeeTemplate")]
        public Task<EmployeeTemplate?> GetAsync(string idOrName, CancellationToken token = default)
        {
            return _Transport.GetAsync<EmployeeTemplate>(Item(idOrName), null, token);
        }

        /// <summary>
        /// Change a template (tenant admin).
        /// </summary>
        /// <param name="idOrName">Template id or name.</param>
        /// <param name="request">The fields to change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when idOrName is null or empty.</exception>
        [DashboardExport("updateEmployeeTemplate")]
        public Task<EmployeeTemplate?> UpdateAsync(string idOrName, EmployeeTemplateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PutAsync<EmployeeTemplate>(Item(idOrName), request, null, token);
        }

        /// <summary>
        /// Remove a template (tenant admin).
        /// </summary>
        /// <param name="idOrName">Template id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The removed template.</returns>
        /// <exception cref="ArgumentException">Thrown when idOrName is null or empty.</exception>
        [DashboardExport("deleteEmployeeTemplate")]
        public Task<EmployeeTemplate?> DeleteAsync(string idOrName, CancellationToken token = default)
        {
            return _Transport.DeleteAsync<EmployeeTemplate>(Item(idOrName), null, token);
        }

        /// <summary>
        /// Add a template from a role file or from the library (tenant admin).
        /// </summary>
        /// <param name="request">Markdown, or LibraryName.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        [DashboardExport("importEmployeeTemplate")]
        public Task<EmployeeTemplate?> ImportAsync(EmployeeTemplateImportRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<EmployeeTemplate>(Root + "/import", request, null, token);
        }

        /// <summary>
        /// One page of the library, in hiring order.
        /// </summary>
        /// <param name="query">Paging, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        [DashboardExport("enumerateEmployeeTemplateLibrary")]
        public Task<EnumerationResult<EmployeeTemplateLibraryEntry>?> EnumerateLibraryAsync(PagedQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<EmployeeTemplateLibraryEntry>>(Root + "/library/enumerate", query ?? new PagedQuery(), null, token);
        }

        /// <summary>
        /// One library role with its whole file.
        /// </summary>
        /// <param name="name">Library name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The entry.</returns>
        /// <exception cref="ArgumentException">Thrown when name is null or empty.</exception>
        [DashboardExport("getEmployeeTemplateLibraryEntry")]
        public Task<EmployeeTemplateLibraryEntry?> GetLibraryEntryAsync(string name, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            return _Transport.GetAsync<EmployeeTemplateLibraryEntry>(Root + "/library/" + ArmadaQueryString.Escape(name), null, token);
        }

        #endregion

        #region Private-Methods

        private static string Item(string id)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return Root + "/" + ArmadaQueryString.Escape(id);
        }

        #endregion
    }
}
