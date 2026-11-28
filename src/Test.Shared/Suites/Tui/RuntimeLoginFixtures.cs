namespace Test.Shared.Suites.Tui
{
    using System;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui.Build;

    /// <summary>
    /// Stub data for the runtime login screens: three Claude Code logins and one Codex login with example.com accounts,
    /// one on a Harbor, with usage for two of them and bound captains.
    /// </summary>
    internal static class RuntimeLoginFixtures
    {
        /// <summary>
        /// JSON of one login.
        /// </summary>
        internal static string Login(string id, string name, string runtime, string? email, string status, string? harborId = null, bool active = true, string mode = "ConfigDirectory", string? usage = null)
        {
            return "{\"Id\":\"" + id + "\",\"Name\":\"" + name + "\",\"Runtime\":\"" + runtime + "\",\"Mode\":\"" + mode + "\",\"ConfigDirectory\":\"" + TestLoginPaths.HostForm(name) + "\"," +
                (harborId != null ? "\"HarborId\":\"" + harborId + "\"," : "") +
                (email != null ? "\"AccountEmail\":\"" + email + "\"," : "") +
                (usage != null ? "\"Usage\":" + usage + "," : "") +
                "\"Status\":\"" + status + "\",\"Active\":" + (active ? "true" : "false") + ",\"LastVerifiedUtc\":\"2026-11-27T10:00:00Z\",\"CreatedUtc\":\"2026-11-01T10:00:00Z\",\"LastUpdateUtc\":\"2026-11-27T10:00:00Z\"}";
        }

        /// <summary>
        /// Usage JSON with a five-hour and a weekly window.
        /// </summary>
        internal static string Usage(string loginId, double fiveHour, double weekly, params string[] captainIds)
        {
            string ids = String.Join(",", Array.ConvertAll(captainIds, c => "\"" + c + "\""));
            return "{\"LoginId\":\"" + loginId + "\",\"CaptainIds\":[" + ids + "],\"Snapshots\":[{\"Runtime\":\"ClaudeCode\",\"Provider\":\"anthropic\",\"CaptainIds\":[" + ids + "],\"CapturedUtc\":\"2026-11-27T10:00:00Z\",\"Status\":\"Ok\",\"Windows\":[" +
                "{\"Name\":\"five_hour\",\"UsedPercent\":" + fiveHour.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"WindowMinutes\":300}," +
                "{\"Name\":\"seven_day\",\"UsedPercent\":" + weekly.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"WindowMinutes\":10080}]}],\"EvaluatedUtc\":\"2026-11-27T10:00:00Z\"}";
        }

        /// <summary>
        /// A compact usage summary as a list row carries it with <c>includeUsage</c>.
        /// </summary>
        internal static string Summary(double fiveHour, double weekly)
        {
            return "{\"FiveHourUsedPercent\":" + fiveHour.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"WeeklyUsedPercent\":" + weekly.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"Band\":\"Comfortable\",\"Stale\":false,\"SnapshotCount\":1,\"ObservedUtc\":\"2026-11-27T10:00:00Z\"}";
        }

        /// <summary>
        /// The captain list JSON: one captain on personal, two on foundation, one on the host default login.
        /// </summary>
        internal static string Captains()
        {
            return "{\"Success\":true,\"PageNumber\":1,\"PageSize\":1000,\"TotalPages\":1,\"TotalRecords\":4,\"Objects\":[" +
                "{\"Id\":\"cpt_1\",\"Name\":\"claude-1\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\",\"LoginId\":\"rlg_personal\"}," +
                "{\"Id\":\"cpt_a\",\"Name\":\"claude-a\",\"Runtime\":\"ClaudeCode\",\"State\":\"Working\",\"LoginId\":\"rlg_foundation\"}," +
                "{\"Id\":\"cpt_b\",\"Name\":\"claude-b\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\",\"LoginId\":\"rlg_foundation\"}," +
                "{\"Id\":\"cpt_c\",\"Name\":\"codex-1\",\"Runtime\":\"Codex\",\"State\":\"Idle\"}]}";
        }

        /// <summary>
        /// The login list JSON.
        /// </summary>
        internal static string List()
        {
            return "{\"Success\":true,\"PageNumber\":1,\"PageSize\":1000,\"TotalPages\":1,\"TotalRecords\":4,\"Objects\":[" +
                Login("rlg_personal", "personal", "ClaudeCode", "personal@example.com", "SignedIn", usage: Summary(38, 12)) + "," +
                Login("rlg_foundation", "foundation", "ClaudeCode", "foundation@example.org", "SignedIn", usage: Summary(81, 64)) + "," +
                Login("rlg_work", "work", "ClaudeCode", "work@example.net", "SignedOut", "hbr_mac") + "," +
                Login("rlg_codexa", "codex-a", "Codex", "codex-a@example.com", "Unverified", null, false) + "]}";
        }

        /// <summary>
        /// A signed-in Build stub with logins, usage, captains, Harbors, verify, and sign-in routes.
        /// </summary>
        internal static StubHttpHandler Stub()
        {
            StubHttpHandler stub = BuildStubs.Server();
            stub.Json("GET", "/api/v1/runtime-logins", List());
            stub.Json("GET", "/api/v1/captains", Captains());
            stub.Page("/api/v1/harbors/enumerate", "[{\"Id\":\"hbr_mac\",\"Name\":\"studio-mac\",\"TenantId\":\"ten_default\",\"ConnectionStatus\":\"Connected\",\"Enabled\":true}]");
            stub.Json("GET", "/api/v1/runtime-logins/rlg_personal/usage", Usage("rlg_personal", 38, 12, "cpt_1"));
            stub.Json("GET", "/api/v1/runtime-logins/rlg_foundation/usage", Usage("rlg_foundation", 81, 64, "cpt_a", "cpt_b"));
            stub.Json("GET", "/api/v1/runtime-logins/rlg_work/usage", "{\"LoginId\":\"rlg_work\",\"CaptainIds\":[],\"Snapshots\":[]}");
            stub.Json("GET", "/api/v1/runtime-logins/rlg_codexa/usage", "{\"LoginId\":\"rlg_codexa\",\"CaptainIds\":[],\"Snapshots\":[]}");
            stub.Json("GET", "/api/v1/runtime-logins/rlg_personal", Login("rlg_personal", "personal", "ClaudeCode", "personal@example.com", "SignedIn"));
            stub.Json("GET", "/api/v1/runtime-logins/rlg_work", Login("rlg_work", "work", "ClaudeCode", "work@example.net", "SignedOut", "hbr_mac"));
            stub.Json("GET", "/api/v1/runtime-logins/rlg_personal/captains", "{\"Success\":true,\"PageNumber\":1,\"PageSize\":100,\"TotalPages\":1,\"TotalRecords\":1,\"Objects\":[{\"Id\":\"cpt_1\",\"Name\":\"claude-1\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\",\"LoginId\":\"rlg_personal\"}]}");
            stub.Json("GET", "/api/v1/runtime-logins/rlg_work/captains", "{\"Success\":true,\"PageNumber\":1,\"PageSize\":100,\"TotalPages\":0,\"TotalRecords\":0,\"Objects\":[]}");
            string signIn = "{\"LoginId\":\"rlg_work\",\"HostPlatform\":\"MacOs\",\"ConfigDirectory\":\"" + TestLoginPaths.HostForm("work") + "\",\"Commands\":[{\"Shell\":\"Posix\",\"Command\":\"CLAUDE_CONFIG_DIR=~/.armada/logins/work claude\"}],\"Notes\":[\"Sign in as work@example.net in the browser.\"],\"CanOpenTerminal\":false}";
            stub.Json("GET", "/api/v1/runtime-logins/rlg_work/sign-in", signIn);
            stub.Json("GET", "/api/v1/runtime-logins/rlg_personal/sign-in", signIn.Replace("rlg_work", "rlg_personal").Replace("logins/work", "logins/personal"));
            stub.Json("POST", "/api/v1/runtime-logins/rlg_work/verify", Login("rlg_work", "work", "ClaudeCode", "work@example.net", "SignedIn", "hbr_mac"));
            stub.Json("POST", "/api/v1/runtime-logins/rlg_personal/verify", Login("rlg_personal", "personal", "ClaudeCode", "personal@example.com", "SignedIn"));
            stub.Json("POST", "/api/v1/runtime-logins", Login("rlg_new", "spare", "ClaudeCode", null, "Unverified"));
            stub.Json("GET", "/api/v1/runtime-logins/rlg_new/sign-in", signIn.Replace("rlg_work", "rlg_new").Replace("logins/work", "logins/spare"));
            stub.Json("DELETE", "/api/v1/runtime-logins/rlg_codexa", "{\"LoginId\":\"rlg_codexa\",\"CaptainIds\":[]}");
            return stub;
        }
    }
}
