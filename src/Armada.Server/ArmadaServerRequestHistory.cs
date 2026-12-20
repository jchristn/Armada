namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Inbound;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Core.Storage;
    using Armada.Runtimes;
    using Armada.Server.Hosting;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using Armada.Server.Routes;
    using Armada.Server.WebSocket;
    using ArmadaConstants = Armada.Core.Constants;
    using SyslogLogging;
    using Voltaic;
    using Voltaic.Core;
    using Voltaic.Mcp;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// Captures REST request history (headers, query and a body snapshot) and purges expired entries.
    /// Split from ArmadaServer (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class ArmadaServerRequestHistory
    {
        #region Private-Members

        private const string _OmittedHeadersKey = "X-Armada-Omitted-Headers";
        private readonly string _Header = "[ArmadaServerRequestHistory] ";
        private readonly ArmadaServer _Server;
        private readonly ArmadaServerComponents _Components;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal ArmadaServerRequestHistory(ArmadaServer admiral)
        {
            _Server = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Components = admiral.Components;
        }

        #endregion

        #region Internal-Methods

        internal async Task CaptureRequestHistoryAsync(HttpContextBase ctx)
        {
            try
            {
                string route = ctx.Request.Url.RawWithoutQuery ?? String.Empty;
                if (!_Components.RequestHistoryCapture.ShouldCapture(route)) return;

                AuthContext? auth = null;
                _Components.RequestAuthContexts.TryGetValue(ctx, out auth);

                RequestHistoryCaptureInput input = new RequestHistoryCaptureInput
                {
                    Method = ctx.Request.Method.ToString().ToUpperInvariant(),
                    Route = route,
                    RouteTemplate = route,
                    QueryString = ExtractQueryString(ctx),
                    StatusCode = ctx.Response.StatusCode,
                    DurationMs = Math.Round(ctx.Timestamp.TotalMs ?? 0, 2),
                    RequestSizeBytes = ctx.Request.ContentLength,
                    ResponseSizeBytes = ctx.Response.ContentLength,
                    RequestContentType = ctx.Request.ContentType,
                    ResponseContentType = ctx.Response.ContentType,
                    ClientIp = ctx.Request.Source?.IpAddress?.ToString(),
                    CorrelationId = ctx.Request.Headers.Get("X-Correlation-Id") ?? ctx.Request.Headers.Get("X-Request-Id"),
                    RequestHeaders = ExtractHeaders(ctx.Request.Headers),
                    ResponseHeaders = ExtractHeaders(ctx.Response.Headers),
                    RequestBodyText = ReadRequestBodySnapshot(ctx),
                    ResponseBodyText = ReadBodySnapshot(ctx.Response.ContentType, ctx.Response.ContentLength, () => ctx.Response.DataAsString)
                };

                RequestHistoryRecord record = _Components.RequestHistoryCapture.BuildRecord(auth, input);
                await _Components.Database.RequestHistory.CreateAsync(record.Entry, record.Detail, _Components.TokenSource.Token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "request history capture error: " + ex.ToString());
            }
        }

        internal static Dictionary<string, string?> ExtractHeaders(System.Collections.Specialized.NameValueCollection headers)
        {
            // The captured header map is bounded (RequestHistoryCaptureInput, MaxConfigItems): past the limit the rest are
            // counted in an explicit marker entry instead of being kept.
            Dictionary<string, string?> results = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            int omitted = 0;
            foreach (string? key in headers.AllKeys)
            {
                if (String.IsNullOrWhiteSpace(key)) continue;
                if (results.Count >= CollectionLimits.MaxConfigItems - 1 && !results.ContainsKey(key))
                {
                    omitted++;
                    continue;
                }
                results[key] = headers.Get(key);
            }
            if (omitted > 0) results[_OmittedHeadersKey] = omitted.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return results;
        }

        // A body read under a limit by its route (O-28) is not read again: a chunked one would be read past its limit.
        private string? ReadRequestBodySnapshot(HttpContextBase ctx)
        {
            if (InboundBody.TryGetRead(ctx.Request, out BoundedBody? read) && read != null)
                return read.TooLarge ? null : ReadBodySnapshot(ctx.Request.ContentType, read.Body.Length, () => Encoding.UTF8.GetString(read.Body));
            return ReadBodySnapshot(ctx.Request.ContentType, ctx.Request.ContentLength, () => ctx.Request.DataAsString);
        }

        internal string? ReadBodySnapshot(string? contentType, long contentLength, Func<string?> reader)
        {
            int maxPreviewBytes = Math.Max(_Components.Settings.RequestHistoryMaxBodyBytes * 4, _Components.Settings.RequestHistoryMaxBodyBytes);
            if (contentLength > maxPreviewBytes && !IsTextualContent(contentType)) return null;
            if (contentLength > maxPreviewBytes && String.IsNullOrWhiteSpace(contentType)) return null;

            try
            {
                return reader();
            }
            catch
            {
                return null;
            }
        }

        internal static bool IsTextualContent(string? contentType)
        {
            if (String.IsNullOrWhiteSpace(contentType)) return true;
            return contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
                || contentType.Contains("json", StringComparison.OrdinalIgnoreCase)
                || contentType.Contains("xml", StringComparison.OrdinalIgnoreCase)
                || contentType.Contains("javascript", StringComparison.OrdinalIgnoreCase)
                || contentType.Contains("x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase);
        }

        internal static string? ExtractQueryString(HttpContextBase ctx)
        {
            string? rawWithQuery = ctx.Request.Url.RawWithQuery;
            int idx = !String.IsNullOrWhiteSpace(rawWithQuery) ? rawWithQuery.IndexOf('?') : -1;
            if (!String.IsNullOrWhiteSpace(rawWithQuery) && idx >= 0)
            {
                if (idx == rawWithQuery.Length - 1) return null;
                return rawWithQuery.Substring(idx + 1);
            }

            object? url = ctx.Request.Url;
            string? reflectedUrlQuery = ExtractQueryStringFromObject(url);
            if (!String.IsNullOrWhiteSpace(reflectedUrlQuery))
                return reflectedUrlQuery;

            return ExtractQueryStringFromObject(ctx.Request);
        }

        internal static string? ExtractQueryStringFromObject(object? source)
        {
            if (source == null) return null;

            Type type = source.GetType();

            foreach (string propertyName in new[] { "Querystring", "QueryString", "Query" })
            {
                System.Reflection.PropertyInfo? property = type.GetProperty(propertyName);
                if (property == null) continue;

                object? value = property.GetValue(source);
                string? serialized = SerializeQueryValue(value);
                if (!String.IsNullOrWhiteSpace(serialized))
                    return serialized;
            }

            return null;
        }

        internal static string? SerializeQueryValue(object? value)
        {
            if (value == null) return null;

            if (value is string stringValue)
            {
                if (String.IsNullOrWhiteSpace(stringValue)) return null;
                return stringValue.StartsWith('?') ? stringValue.Substring(1) : stringValue;
            }

            if (value is System.Collections.Specialized.NameValueCollection nameValueCollection)
            {
                List<string> parts = new List<string>();
                foreach (string? key in nameValueCollection.AllKeys)
                {
                    if (String.IsNullOrWhiteSpace(key)) continue;
                    string? itemValue = nameValueCollection.Get(key);
                    parts.Add(String.IsNullOrEmpty(itemValue)
                        ? Uri.EscapeDataString(key)
                        : Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(itemValue));
                }

                return parts.Count > 0 ? String.Join("&", parts) : null;
            }

            if (value is System.Collections.IDictionary dictionary)
            {
                List<string> parts = new List<string>();
                foreach (System.Collections.DictionaryEntry entry in dictionary)
                {
                    if (entry.Key == null) continue;
                    string key = entry.Key.ToString() ?? String.Empty;
                    if (String.IsNullOrWhiteSpace(key)) continue;

                    string? itemValue = entry.Value?.ToString();
                    parts.Add(String.IsNullOrEmpty(itemValue)
                        ? Uri.EscapeDataString(key)
                        : Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(itemValue));
                }

                return parts.Count > 0 ? String.Join("&", parts) : null;
            }

            if (value is System.Collections.IEnumerable enumerable)
            {
                List<string> parts = new List<string>();
                foreach (object? item in enumerable)
                {
                    if (item == null) continue;

                    Type itemType = item.GetType();
                    System.Reflection.PropertyInfo? keyProperty = itemType.GetProperty("Key");
                    System.Reflection.PropertyInfo? valueProperty = itemType.GetProperty("Value");
                    if (keyProperty == null || valueProperty == null) continue;

                    string? key = keyProperty.GetValue(item)?.ToString();
                    if (String.IsNullOrWhiteSpace(key)) continue;

                    string? itemValue = valueProperty.GetValue(item)?.ToString();
                    parts.Add(String.IsNullOrEmpty(itemValue)
                        ? Uri.EscapeDataString(key)
                        : Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(itemValue));
                }

                return parts.Count > 0 ? String.Join("&", parts) : null;
            }

            return null;
        }

        internal async Task PurgeExpiredRequestHistoryAsync(CancellationToken token)
        {
            if (!_Components.Settings.RequestHistoryEnabled || _Components.Settings.RequestHistoryRetentionDays <= 0)
                return;

            try
            {
                int deleted = await _Components.Database.RequestHistory.DeleteByFilterAsync(new RequestHistoryQuery
                {
                    ToUtc = DateTime.UtcNow.AddDays(-_Components.Settings.RequestHistoryRetentionDays)
                }, token).ConfigureAwait(false);

                if (deleted > 0)
                {
                    _Components.Logging.Debug(_Header + "purged " + deleted + " expired request history records");
                }
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "request history purge error: " + ex.ToString());
            }
        }

        #endregion
    }
}
