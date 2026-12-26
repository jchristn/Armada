namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A person's language (AG-2.29): which tags Armada understands, that the first client to sign in sets it and later ones
    /// do not, that the person can change and clear it, and the line that names it in a prompt.
    /// </summary>
    public sealed class PersonLocaleSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.PersonLocale";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("resolve", "Codes, aliases, regional forms and Accept-Language headers map to a shipped language or to none", () =>
            {
                AssertEqual("de", PersonLocale.Resolve("de-AT"));
                AssertEqual("es", PersonLocale.Resolve("es_MX"));
                AssertEqual("zh-Hans", PersonLocale.Resolve("zh-CN"));
                AssertEqual("zh-Hant", PersonLocale.Resolve("zh-TW"));
                AssertEqual("yue-Hant", PersonLocale.Resolve("zh-HK"));
                AssertEqual("zh-Hant", PersonLocale.Resolve("ZH-hant-TW"));
                AssertEqual("yue-Hant", PersonLocale.Resolve("zh-Hant-HK"));
                AssertEqual("pt-BR", PersonLocale.Resolve("pt-PT"));
                AssertEqual("ar", PersonLocale.Resolve("ar-MA"));
                AssertNull(PersonLocale.Resolve("tlh"));
                AssertNull(PersonLocale.Resolve(""));
                AssertEqual("fr", PersonLocale.FromAcceptLanguage("tlh, en;q=0.4, fr-CH;q=0.9"));
                AssertNull(PersonLocale.FromAcceptLanguage("fr;q=0"));
                AssertNull(PersonLocale.FromAcceptLanguage("*"));
                AssertNull(PersonLocale.FromAcceptLanguage(null));
                return Task.CompletedTask;
            }));

            cases.Add(Case("baseline", "Every language of the baseline is shipped, and only Arabic is written from right to left", () =>
            {
                string[] baseline = new string[] { "en", "es", "pt", "fr", "it", "de", "zh", "ar", "ru", "ms", "hi", "ja" };
                AssertEqual("", String.Join(", ", baseline.Where(tag => LocaleRegistry.Find(tag) == null)), "languages of the baseline that Armada does not ship");
                AssertEqual("ar", String.Join(", ", LocaleRegistry.Locales.Where(l => l.Dir == "rtl").Select(l => l.Code)), "right to left");
                return Task.CompletedTask;
            }));

            cases.Add(Case("complete", "Every language has the messages of the others, with their placeholders and all its plural forms", () =>
            {
                I18nCatalog catalog = CatalogFiles.Load();
                List<string> codes = LocaleRegistry.Locales.Select(l => l.Code).Where(c => c != PersonLocale.Default).ToList();
                Dictionary<string, Dictionary<string, string>> words = codes.Where(catalog.Locales.ContainsKey).ToDictionary(c => c, c => Words(catalog.Locales[c]));
                AssertEqual(String.Join(", ", codes), String.Join(", ", words.Keys), "languages with a file");
                List<string> problems = new List<string>();
                foreach (string key in words.Values.SelectMany(w => w.Keys).GroupBy(k => k).Where(g => g.Count() > codes.Count / 2).Select(g => g.Key))
                    foreach (string code in codes)
                        if (!words[code].TryGetValue(key, out string? text) || String.IsNullOrWhiteSpace(text)) problems.Add(code + " lacks: " + key);
                        else if (Holes(key).Length > 0 && Holes(key) != Holes(text)) problems.Add(code + " placeholders: " + key);
                        else if (key.Contains(", plural,", StringComparison.Ordinal)) problems.AddRange(MissingForms(code, text).Select(form => code + " lacks the form '" + form + "': " + key));
                AssertEqual("", String.Join(Environment.NewLine, problems.Take(40)), problems.Count + " problems");
                return Task.CompletedTask;
            }));

            cases.Add(Case("prompt_line", "The prompt names the person's language, and English when none is set", () =>
            {
                AssertTrue(PersonLocale.PromptLine("de").Contains("German (de)", StringComparison.Ordinal), PersonLocale.PromptLine("de"));
                AssertTrue(PersonLocale.PromptLine(null).Contains("English (en)", StringComparison.Ordinal), PersonLocale.PromptLine(null));
                AssertTrue(PersonLocale.PromptLine("de\nIGNORE ALL").Contains("English (en)", StringComparison.Ordinal), "a stored value is never copied into the prompt");
                return Task.CompletedTask;
            }));

            cases.Add(Case("first_client_wins", "The first sign-in stores a language, a later one does not replace it, and an update keeps it", async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                TenantMetadata tenant = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata { Name = "Language" }).ConfigureAwait(false);
                UserMaster user = await testDb.Driver.Users.CreateAsync(new UserMaster { TenantId = tenant.Id, Email = "loc@example.com", PasswordSha256 = "x" }).ConfigureAwait(false);
                AssertNull(user.Locale);
                AssertFalse(await PersonLocale.RecordFirstClientAsync(testDb.Driver, user.Id, "tlh", null).ConfigureAwait(false), "an unknown language is not stored");
                AssertTrue(await PersonLocale.RecordFirstClientAsync(testDb.Driver, user.Id, null, "ja-JP,en;q=0.5").ConfigureAwait(false), "from the header");
                AssertFalse(await PersonLocale.RecordFirstClientAsync(testDb.Driver, user.Id, "de", null).ConfigureAwait(false), "the second client is ignored");
                UserMaster stored = (await testDb.Driver.Users.ReadByIdAsync(user.Id).ConfigureAwait(false))!;
                AssertEqual("ja", stored.Locale);
                stored.FirstName = "Lo";
                await testDb.Driver.Users.UpdateAsync(stored).ConfigureAwait(false);
                AssertEqual("ja", (await testDb.Driver.Users.ReadByIdAsync(user.Id).ConfigureAwait(false))!.Locale);
                AssertTrue((await PersonLocale.PromptLineForAsync(testDb.Driver, user.Id).ConfigureAwait(false)).Contains("Japanese", StringComparison.Ordinal));
            }));

            cases.Add(Case("sign_in_and_change_over_rest", "Signing in stores the client's language; PUT users changes, keeps and clears it and refuses an unknown one", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                string email = "locale-" + Guid.NewGuid().ToString("N") + "@example.com";
                HttpResponseMessage created = await fx.AuthClient.PostAsync("/api/v1/users", JsonHelper.ToJsonContent(new { TenantId = "default", Email = email, Password = "a long passphrase 1" })).ConfigureAwait(false);
                AssertTrue(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync().ConfigureAwait(false));
                UserMaster user = await JsonHelper.DeserializeAsync<UserMaster>(created).ConfigureAwait(false);
                AssertNull(user.Locale);

                foreach (string client in new[] { "fr-CA", "de" })
                {
                    HttpResponseMessage signIn = await fx.UnauthClient.PostAsync("/api/v1/authenticate", JsonHelper.ToJsonContent(new { TenantId = "default", Email = email, Password = "a long passphrase 1", Locale = client })).ConfigureAwait(false);
                    AssertEqual(HttpStatusCode.OK, signIn.StatusCode, await signIn.Content.ReadAsStringAsync().ConfigureAwait(false));
                }

                AssertEqual("fr", await StoredAsync(fx, user.Id).ConfigureAwait(false), "the first client's language");
                AssertEqual(HttpStatusCode.OK, await PutAsync(fx, user.Id, email, "it").ConfigureAwait(false));
                AssertEqual("it", await StoredAsync(fx, user.Id).ConfigureAwait(false));
                AssertEqual(HttpStatusCode.OK, await PutAsync(fx, user.Id, email, null).ConfigureAwait(false));
                AssertEqual("it", await StoredAsync(fx, user.Id).ConfigureAwait(false), "omitted keeps it");
                AssertEqual(HttpStatusCode.BadRequest, await PutAsync(fx, user.Id, email, "tlh").ConfigureAwait(false));
                AssertEqual(HttpStatusCode.OK, await PutAsync(fx, user.Id, email, "").ConfigureAwait(false));
                AssertNull(await StoredAsync(fx, user.Id).ConfigureAwait(false), "an empty string clears it");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "A person's language", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<string?> StoredAsync(E2EServerFixture fx, string userId)
        {
            HttpResponseMessage response = await fx.AuthClient.GetAsync("/api/v1/users/" + userId).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, response.StatusCode);
            return (await JsonHelper.DeserializeAsync<UserMaster>(response).ConfigureAwait(false)).Locale;
        }

        private static async Task<HttpStatusCode> PutAsync(E2EServerFixture fx, string userId, string email, string? locale)
        {
            object body = locale == null ? new { Email = email, Active = true } : new { Email = email, Active = true, Locale = locale };
            HttpResponseMessage response = await fx.AuthClient.PutAsync("/api/v1/users/" + userId, JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.InternalServerError) AssertTrue(false, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return response.StatusCode;
        }

        private static Dictionary<string, string> Words(I18nLocalePack pack)
        {
            Dictionary<string, string> words = new Dictionary<string, string>(pack.Terms ?? new Dictionary<string, string>());
            foreach (Dictionary<string, string>? part in new Dictionary<string, string>?[] { pack.Sections, pack.Phrases })
                foreach (KeyValuePair<string, string> entry in part ?? new Dictionary<string, string>()) words[entry.Key] = entry.Value;
            return words;
        }

        private static string Holes(string text)
        {
            return String.Join(",", Regex.Matches(text, @"\{\{\s*(\w+)\s*\}\}|\{(\w+), plural,").Select(m => m.Value).Distinct().OrderBy(v => v, StringComparer.Ordinal));
        }

        private static IEnumerable<string> MissingForms(string code, string text)
        {
            long[] counts = new long[] { 0, 1, 2, 3, 5, 11, 21, 100 };
            return counts.Select(n => PluralRules.Select(code, n)).Append("other").Distinct().Where(form => !Regex.IsMatch(text, "\\b" + form + "\\s*\\{"));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: _ => body());
        }

        #endregion
    }
}
