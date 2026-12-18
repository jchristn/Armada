namespace Armada.Helm.Commands
{
    using System;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;

    /// <summary>
    /// Base of the <c>armada a2a</c> commands: it resolves an agent's address and makes the HTTP client that calls it.
    /// The target Admiral's credential is sent only to the target Admiral; another agent gets the --token given, or none.
    /// </summary>
    /// <typeparam name="T">Settings type.</typeparam>
    public abstract class A2ACommandBase<T> : EmployeeCommandBase<T> where T : A2ASettings
    {
        /// <summary>
        /// The address of an agent: a URL as given, or an employee of the target Admiral by id or name.
        /// </summary>
        /// <param name="urlOrEmployee">URL, employee id or employee name.</param>
        /// <returns>The address, or null when no exposed employee has that name.</returns>
        /// <exception cref="ArgumentNullException">When the value is missing.</exception>
        protected async Task<string?> AgentUrlAsync(string urlOrEmployee)
        {
            if (String.IsNullOrWhiteSpace(urlOrEmployee)) throw new ArgumentNullException(nameof(urlOrEmployee));
            if (IsUrl(urlOrEmployee)) return urlOrEmployee.Trim().TrimEnd('/');
            Employee? employee = await ReadEmployeeAsync(urlOrEmployee).ConfigureAwait(false);
            if (employee == null || String.IsNullOrEmpty(employee.Handle)) return null;
            return GetBaseUrl().TrimEnd('/') + "/a2a/" + Uri.EscapeDataString(employee.TenantId ?? Constants.DefaultTenantId) + "/" + Uri.EscapeDataString(employee.Handle);
        }

        /// <summary>
        /// An HTTP client for one address, carrying the right credential.
        /// </summary>
        /// <param name="settings">Settings, for --token.</param>
        /// <param name="url">The address it calls.</param>
        /// <returns>The client; the caller disposes it.</returns>
        /// <exception cref="ArgumentNullException">When settings or url is null.</exception>
        protected HttpClient CreateA2AClient(T settings, string url)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(url);
            HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds) };
            if (!String.IsNullOrEmpty(settings.AgentToken))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.AgentToken);
            else if (url.StartsWith(GetBaseUrl().TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase))
                GetTarget().ApplyCredentials(client.DefaultRequestHeaders);
            return client;
        }

        /// <summary>
        /// Whether a value is an http or https URL.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>True for a URL.</returns>
        protected static bool IsUrl(string value)
        {
            return Uri.TryCreate(value?.Trim(), UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
