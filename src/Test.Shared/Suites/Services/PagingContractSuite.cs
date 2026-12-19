namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Errors;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.19 without a database: which paging members count, what a token holds, and that every paged query has a total order.
    /// </summary>
    public sealed class PagingContractSuite : IArmadaTestSuite
    {
        private const string _SuiteId = "Services.PagingContract";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("every_paged_query_has_a_total_order", "Every paged query of both providers ends its ORDER BY with a unique column", () =>
            {
                string root = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Database");
                List<string> offenders = new List<string>();
                int found = 0;
                foreach (string path in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
                {
                    string relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                    string[] lines = File.ReadAllLines(path);
                    offenders.AddRange(PagedQueryOrderScanner.Offenders(relative, lines, out int inFile));
                    bool builder = relative.EndsWith("QueryBuilder.cs", StringComparison.Ordinal);
                    string[] orders = builder ? lines : lines.Where(line => line.TrimStart().StartsWith("? \" ORDER BY", StringComparison.Ordinal) || line.TrimStart().StartsWith(": \" ORDER BY", StringComparison.Ordinal)).ToArray();
                    offenders.AddRange(PagedQueryOrderScanner.BuilderOffenders(relative, orders));
                    found += inFile;
                }

                AssertEqual(0, offenders.Count, "end the ORDER BY with the id:\n" + String.Join("\n", offenders));
                AssertTrue(found > 150, "the scan sees the paged queries: " + found);
            }));

            cases.Add(Case("order_scan_recognizes_a_missing_tie_break", "The order scan reports each way a paged query is written when its tie-break is missing", () =>
            {
                AssertOffends("cmd.CommandText = \"SELECT * FROM t\" + where + \" ORDER BY created_utc \" + orderDirection + \" LIMIT \" + query.Limit + \" OFFSET \" + query.Offset + \";\";");
                AssertOffends("cmd.CommandText = \"SELECT * FROM t\" +", "    \" ORDER BY created_utc \" + orderDirection +", "    \" LIMIT \" + query.Limit + \" OFFSET \" + query.Offset + \";\";");
                AssertOffends("    + \" ORDER BY created_utc DESC LIMIT @page_size OFFSET @offset;\";");
                AssertOffends("\"SELECT * FROM t\" + where + \" ORDER BY id, created_utc DESC\" + SqliteCommandHelper.Page(offset, size) + \";\",");
                AssertOffends("return await SqliteBoundedPage.ReadAsync(conn,", "    \"FROM t WHERE a = @a\",", "    \"created_utc \" + direction,");
                AssertOffends("return BlackBoxSqlPaging.PageAsync(_Sql, \"SELECT COUNT(*) FROM t\",", "    \"SELECT * FROM t ORDER BY created_utc ASC\",", "    bind, query, FromReader, token);");
                AssertPasses("    + \" ORDER BY created_utc DESC, id DESC LIMIT @page_size OFFSET @offset;\";");
                AssertPasses("return await SqliteBoundedPage.ReadAsync(conn,", "    \"FROM t WHERE a = @a\",", "    \"created_utc \" + direction + \", id \" + direction,");
                AssertPasses("return _Sql.QueryAsync(\"SELECT \" + keys + \", COUNT(*) FROM t GROUP BY \" + keys + \" ORDER BY \" + keys + _Sql.Page(0, 10) + \";\", bind, read, token);");
                AssertOffends("return _Sql.QueryAsync(\"SELECT \" + keys + \", COUNT(*) FROM t GROUP BY \" + keys + \" ORDER BY \" + day + _Sql.Page(0, 10) + \";\", bind, read, token);");
                AssertEqual(1, PagedQueryOrderScanner.BuilderOffenders("x", new[] { "result.OrderBy = \" ORDER BY name \" + direction;" }).Count, "a builder without a tie-break");
            }));

            cases.Add(Case("one_position", "A page starts at a skip or at a token, never both, and its size is bounded", () =>
            {
                AssertEqual(20, new EnumerationQuery { Skip = 20, MaxResults = 10 }.Offset, "a skip and a size");
                AssertEqual(7, new EnumerationQuery { Skip = 7 }.Offset, "skip");
                AssertEqual(CollectionLimits.DefaultPageSize, new EnumerationQuery { Skip = 7 }.Limit, "default size");
                AssertEqual(1000, new EnumerationQuery { MaxResults = 5000 }.Limit, "the size is bounded from above");
                AssertEqual(1, new EnumerationQuery { MaxResults = 0 }.Limit, "and from below");
                AssertEqual(0, new EnumerationQuery { Skip = -4 }.Offset, "a negative skip is none");

                string token = EnumerationResult<int>.Page(new EnumerationQuery { MaxResults = 1 }, new List<int> { 1, 2 }).ContinuationToken!;
                AssertRefused(PagingException.MixedCode, new EnumerationQuery { Skip = 20, ContinuationToken = token });
                AssertEqual(1, new EnumerationQuery { Skip = 0, ContinuationToken = token }.Offset, "a skip of 0 is no position");
                AssertRefused(PagingException.InvalidTokenCode, new EnumerationQuery { ContinuationToken = "x" });

                string json = JsonSerializer.Serialize(new EnumerationQuery { MaxResults = 50, Skip = 5 });
                EnumerationQuery read = JsonSerializer.Deserialize<EnumerationQuery>(json)!;
                AssertEqual(5, read.Offset, "a typed query keeps its position over the wire: " + json);
                AssertEqual(50, read.Limit, "size after a round trip");
                string history = JsonSerializer.Serialize(new CaptainSelectionHistoryQuery { Skip = 5 });
                AssertEqual(5, JsonSerializer.Deserialize<CaptainSelectionHistoryQuery>(history)!.Offset, "a query type with its own default size: " + history);

                EnumerationQuery fromQuerystring = new EnumerationQuery();
                fromQuerystring.ApplyQuerystringOverrides(key => key == "maxResults" ? "30" : key == "skip" ? "60" : null);
                AssertEqual(60, fromQuerystring.Offset, "querystring skip");
                AssertEqual(30, fromQuerystring.Limit, "querystring maxResults");
            }));

            cases.Add(Case("token_contents", "A token is opaque text, holds no filter value, and is refused when damaged or from another version", () =>
            {
                EnumerationQuery query = new EnumerationQuery { MaxResults = 1, TenantId = "ten_secret", UserId = "usr_secret", Status = "Failed" };
                EnumerationResult<Fleet> page = EnumerationResult<Fleet>.Create(query, new List<Fleet> { new Fleet("a") }, 2);
                string token = page.ContinuationToken!;
                AssertTrue(token.All(c => Char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_'), "safe in a URL: " + token);
                string padded = token.Replace('-', '+').Replace('_', '/');
                string text = System.Text.Encoding.Latin1.GetString(Convert.FromBase64String(padded.PadRight((padded.Length + 3) / 4 * 4, '=')));
                foreach (string hidden in new[] { "ten_secret", "usr_secret", "Failed" }) AssertFalse(text.Contains(hidden, StringComparison.Ordinal), "the token does not show " + hidden);

                ContinuationToken decoded = ContinuationToken.Decode(token);
                AssertEqual(1, decoded.Offset!.Value, "next offset");
                decoded.Version = 2;
                AssertThrows(PagingException.InvalidTokenCode, () => ContinuationToken.Decode(decoded.Encode()));
                AssertThrows(PagingException.InvalidTokenCode, () => ContinuationToken.Decode(token.Substring(0, token.Length - 2)));
                AssertThrows(PagingException.InvalidTokenCode, () => ContinuationToken.Decode(new string('A', 5000)));
                AssertThrows(PagingException.InvalidTokenCode, () => ContinuationToken.Decode(new ContinuationToken { Offset = -1 }.Encode()));

                AssertNull(EnumerationResult<Fleet>.Create(new EnumerationQuery { MaxResults = 1, Skip = 1 }, new List<Fleet> { new Fleet("b") }, 2).ContinuationToken, "the last page has none");
            }));

            cases.Add(Case("walk_keeps_its_clock", "A range that ends now is counted from the start of the walk on every page, and a token without that time is refused", () =>
            {
                EnumerationQuery first = new EnumerationQuery { MaxResults = 1 };
                DateTime started = first.ClockUtc;
                EnumerationResult<Fleet> page = EnumerationResult<Fleet>.Create(first, new List<Fleet> { new Fleet("a") }, 3);
                EnumerationQuery second = new EnumerationQuery { MaxResults = 1, ContinuationToken = page.ContinuationToken };
                AssertEqual(started, second.ClockUtc, "the second page reads the time from the token");
                EnumerationResult<Fleet> next = EnumerationResult<Fleet>.Create(second, new List<Fleet> { new Fleet("b") }, 3);
                AssertEqual(started, new EnumerationQuery { ContinuationToken = next.ContinuationToken }.ClockUtc, "and passes it on");

                string plain = EnumerationResult<Fleet>.Create(new EnumerationQuery { MaxResults = 1 }, new List<Fleet> { new Fleet("a") }, 3).ContinuationToken!;
                AssertThrows(PagingException.MismatchedTokenCode, () => { DateTime unused = new EnumerationQuery { ContinuationToken = plain }.ClockUtc; });
            }));

            cases.Add(Case("walk_moves_by_token", "MoveNext follows the token with the size of the first page, from the start or a skip, and stops at the last page", () =>
            {
                List<int> all = Enumerable.Range(0, 7).ToList();
                foreach (EnumerationQuery query in new[] { new EnumerationQuery { MaxResults = 2, Skip = 1 }, new EnumerationQuery { MaxResults = 2 } })
                {
                    int start = query.Offset;
                    List<int> seen = new List<int>();
                    EnumerationResult<int> page;
                    do
                    {
                        page = EnumerationResult<int>.Page(query, all);
                        AssertTrue(page.Objects.Count <= 2, "size kept: " + page.Objects.Count);
                        seen.AddRange(page.Objects);
                    }
                    while (query.MoveNext(page));
                    AssertEqual(String.Join(",", all.Skip(start)), String.Join(",", seen), "every record from " + start);
                }

                EnumerationQuery unchanged = new EnumerationQuery { MaxResults = 2 };
                AssertFalse(unchanged.MoveNext((string?)null), "no token, no next page");
                AssertNull(unchanged.ContinuationToken, "and the query is as it was");
            }));

            cases.Add(Case("token_belongs_to_its_filter", "A token is refused with another filter, order or scope, and the page size may change", () =>
            {
                string token = EnumerationResult<int>.Page(new EnumerationQuery { MaxResults = 1, Status = "Failed" }, new List<int> { 1, 2, 3 }).ContinuationToken!;
                AssertEqual(2, EnumerationResult<int>.Page(new EnumerationQuery { MaxResults = 5, Status = "Failed", ContinuationToken = token }, new List<int> { 1, 2, 3 }).Objects.Count, "another size");
                AssertThrows(PagingException.MismatchedTokenCode, () => EnumerationResult<int>.Page(new EnumerationQuery { Status = "Pending", ContinuationToken = token }, new List<int> { 1, 2, 3 }));
                AssertThrows(PagingException.MismatchedTokenCode, () => EnumerationResult<int>.Page(new EnumerationQuery { Status = "Failed", Order = EnumerationOrderEnum.CreatedAscending, ContinuationToken = token }, new List<int> { 1, 2, 3 }));
                EnumerationQuery scoped = new EnumerationQuery { Status = "Failed", ContinuationToken = token };
                scoped.BindTo("usr_other");
                AssertThrows(PagingException.MismatchedTokenCode, () => EnumerationResult<int>.Page(scoped, new List<int> { 1, 2, 3 }));
            }));

            cases.Add(Case("typed_errors", "Each paging refusal is registered and reaches MCP as InvalidArgument with its code", () =>
            {
                foreach (string code in new[] { PagingException.MixedCode, PagingException.InvalidTokenCode, PagingException.MismatchedTokenCode, PagingException.InvalidValue("skip").Code })
                {
                    AssertTrue(ErrorCodeRegistry.Entries.Any(entry => entry.Code == code), code + " is registered");
                    McpToolError error = McpToolError.FromException(new PagingException(code, "x"));
                    AssertEqual(code, error.Code, "MCP code");
                    AssertEqual(McpToolErrorCodeEnum.InvalidArgument, error.ErrorCode, "MCP category");
                }
            }));

            return new TestSuiteDescriptor(_SuiteId, "Paging contract", cases);
        }

        private static void AssertOffends(params string[] lines)
        {
            AssertEqual(1, PagedQueryOrderScanner.Offenders("x", lines, out int _).Count, "reported: " + String.Join(" ", lines));
        }

        private static void AssertPasses(params string[] lines)
        {
            AssertEqual(0, PagedQueryOrderScanner.Offenders("x", lines, out int _).Count, "accepted: " + String.Join(" ", lines));
        }

        private static void AssertRefused(string code, EnumerationQuery query)
        {
            AssertThrows(code, () => { int offset = query.Offset; });
        }

        private static void AssertThrows(string code, Action act)
        {
            string? actual = null;
            try
            {
                act();
            }
            catch (PagingException ex)
            {
                actual = ex.Code;
            }

            AssertEqual(code, actual, "refusal code");
        }

        private static TestCaseDescriptor Case(string id, string name, Action body)
        {
            return new TestCaseDescriptor(suiteId: _SuiteId, caseId: id, displayName: name, executeAsync: (CancellationToken token) => { body(); return Task.CompletedTask; }, tags: new List<string> { TestTags.Positive });
        }
    }
}
