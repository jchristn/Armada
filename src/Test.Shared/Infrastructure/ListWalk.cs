namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json.Nodes;
    using System.Threading.Tasks;

    /// <summary>
    /// Checks one list of a live server, whatever its route or tool, through a function that sends one request and gives
    /// back the reply text: a walk by continuation token, the maximum size, and each refusal.
    /// </summary>
    public sealed class ListWalk
    {
        #region Public-Members

        /// <summary>
        /// Problems found so far, each starting with the list's name.
        /// </summary>
        public List<string> Problems { get; } = new List<string>();

        /// <summary>
        /// Lists that answered with a page.
        /// </summary>
        public List<string> Walked { get; } = new List<string>();

        /// <summary>
        /// Lists with more records than one small page, so a token was followed.
        /// </summary>
        public int Followed { get; private set; } = 0;

        #endregion

        #region Private-Members

        private const int _MaxPages = 12;

        private readonly string _OtherListToken;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="otherListToken">A valid token of a list that is not checked with this object.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="otherListToken"/> is null or empty.</exception>
        public ListWalk(string otherListToken)
        {
            if (String.IsNullOrEmpty(otherListToken)) throw new ArgumentNullException(nameof(otherListToken));
            _OtherListToken = otherListToken;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check one list. A list that answers the first request with something other than a page is left out.
        /// </summary>
        /// <param name="name">Name for problems.</param>
        /// <param name="send">Sends one request with the given paging arguments and returns the reply text.</param>
        /// <param name="hasSkip">False for a list that only follows tokens.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task CheckAsync(string name, Func<Dictionary<string, object>, Task<string>> send, bool hasSkip = true)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (send == null) throw new ArgumentNullException(nameof(send));

            string wholeText = await send(Args("maxResults", 100000)).ConfigureAwait(false);
            JsonObject? whole = Page(wholeText);
            if (whole == null) return;
            Walked.Add(name);
            int size = (int?)whole["MaxResults"] ?? 0;
            if (size < 1 || size > 1000) Problems.Add(name + ": maxResults 100000 was answered with MaxResults " + size);

            List<string> expected = Rows(whole);
            List<string> seen = new List<string>();
            string? token = null;
            int pages = 0;
            do
            {
                Dictionary<string, object> args = Args("maxResults", expected.Count > 40 ? 25 : 1);
                if (token != null) args["continuationToken"] = token;
                string text = await send(args).ConfigureAwait(false);
                JsonObject? page = Page(text);
                if (page == null)
                {
                    Problems.Add(name + ": page " + (pages + 1) + " of the walk was refused: " + Short(text));
                    return;
                }

                seen.AddRange(Rows(page));
                token = (string?)page["ContinuationToken"];
                pages++;
            }
            while (token != null && pages < (expected.Count > 40 ? _MaxPages : 45));

            if (pages > 1) Followed++;
            if (seen.Distinct().Count() != seen.Count) Problems.Add(name + ": the walk returned a record twice");
            List<string> missing = expected.Except(seen).ToList();
            if (token == null && missing.Count > 0) Problems.Add(name + ": the walk missed " + missing.Count + " of " + expected.Count + " records, first " + Short(missing[0]));

            await RefusedAsync(name, send, Args("pageNumber", 2), "Removed").ConfigureAwait(false);
            await RefusedAsync(name, send, Args("pageSize", 2), "Removed").ConfigureAwait(false);
            if (hasSkip)
            {
                Dictionary<string, object> mixed = Args("skip", 1);
                mixed["continuationToken"] = _OtherListToken;
                await RefusedAsync(name, send, mixed, "PagingStyleMixed").ConfigureAwait(false);
            }

            await RefusedAsync(name, send, Args("continuationToken", "not-a-token"), "ContinuationTokenInvalid").ConfigureAwait(false);
            await RefusedAsync(name, send, Args("continuationToken", _OtherListToken), "ContinuationTokenMismatch").ConfigureAwait(false);

            if (hasSkip && expected.Count > 1 && expected.Count <= 40)
            {
                Dictionary<string, object> second = Args("maxResults", 1);
                second["skip"] = 1;
                JsonObject? page = Page(await send(second).ConfigureAwait(false));
                if (page == null || !Rows(page).SequenceEqual(seen.Skip(1).Take(1))) Problems.Add(name + ": skip 1 is not the second record of the walk");
            }
        }

        #endregion

        #region Private-Methods

        private async Task RefusedAsync(string name, Func<Dictionary<string, object>, Task<string>> send, Dictionary<string, object> args, string code)
        {
            string text = await send(args).ConfigureAwait(false);
            if (Page(text) != null || !text.Contains("\"" + code + "\"", StringComparison.Ordinal)) Problems.Add(name + ": not refused with " + code + ": " + Short(text));
        }

        private static Dictionary<string, object> Args(string key, object value)
        {
            return new Dictionary<string, object>(StringComparer.Ordinal) { [key] = value };
        }

        private static JsonObject? Page(string text)
        {
            if (!text.TrimStart().StartsWith('{')) return null;
            JsonObject body = JsonNode.Parse(text)!.AsObject();
            return body.ContainsKey("TotalRecords") && body["Success"]?.ToString() != "false" && body.ContainsKey("MaxResults") && Array(body) != null ? body : null;
        }

        private static JsonArray? Array(JsonObject body)
        {
            return body["Objects"] as JsonArray ?? body.Select(p => p.Value).OfType<JsonArray>().FirstOrDefault();
        }

        // The record's id, or its vessel, or the whole record when it has neither.
        private static List<string> Rows(JsonObject body)
        {
            return Array(body)!.Select(row => (row as JsonObject)?["Id"]?.ToJsonString() ?? (row as JsonObject)?["Voyage"]?["Id"]?.ToJsonString() ?? (row as JsonObject)?["VesselId"]?.ToJsonString() ?? row?.ToJsonString() ?? "null").ToList();
        }

        private static string Short(string text)
        {
            return text.Length > 220 ? text.Substring(0, 220) : text;
        }

        #endregion
    }
}
