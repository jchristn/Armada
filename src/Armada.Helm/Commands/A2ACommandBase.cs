namespace Armada.Helm.Commands
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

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
        /// <returns>The address, or null when the employee is not exposed.</returns>
        /// <exception cref="ArgumentNullException">When the value is missing.</exception>
        protected async Task<string?> AgentUrlAsync(string urlOrEmployee)
        {
            if (String.IsNullOrWhiteSpace(urlOrEmployee)) throw new ArgumentNullException(nameof(urlOrEmployee));
            if (IsUrl(urlOrEmployee)) return urlOrEmployee.Trim().TrimEnd('/');
            Employee? employee = await ReadEmployeeAsync(urlOrEmployee).ConfigureAwait(false);
            if (employee == null || String.IsNullOrEmpty(employee.Handle) || employee.Exposure == EmployeeExposureEnum.None) return null;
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
            else if (IsTargetAdmiral(url))
                GetTarget().ApplyCredentials(client.DefaultRequestHeaders);
            return client;
        }

        /// <summary>
        /// Whether an address is below the target Admiral, so that its credential may be sent there.
        /// </summary>
        /// <param name="url">Address.</param>
        /// <returns>True for the target Admiral.</returns>
        /// <exception cref="ArgumentNullException">When url is null.</exception>
        protected bool IsTargetAdmiral(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            return url.StartsWith(GetBaseUrl().TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Say that an employee takes no tasks over A2A, and how that is changed.
        /// </summary>
        /// <param name="employee">The employee, as it was named.</param>
        protected static void WriteNotReachable(string employee)
        {
            HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(employee + " is not exposed, so nobody reaches it over A2A. A signed-in person can open it: armada employee expose \"" + employee + "\" Tenant") + "[/]");
        }

        /// <summary>
        /// What an agent's HTTP error means, in words: which agent answered, and which credential it wants.
        /// </summary>
        /// <param name="url">The address that answered.</param>
        /// <param name="status">Its status.</param>
        /// <returns>Text.</returns>
        protected string DescribeFailure(string url, HttpStatusCode? status)
        {
            string text = (status == null ? "No answer" : ((int)status).ToString()) + " from " + url;
            if (status == HttpStatusCode.Unauthorized || status == HttpStatusCode.Forbidden)
                return text + (IsTargetAdmiral(url) ? ": the Admiral did not accept the credential. Sign in with: armada login" : ": the agent did not accept the credential. Pass its token with --agent-token.");
            if (status == HttpStatusCode.NotFound) return text + ": no agent answers there, or it is not open to you.";
            return text;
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
