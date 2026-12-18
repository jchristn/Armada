namespace Test.Shared.Suites.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for <see cref="Credential"/>: id/tenant/user/token validation, bearer-token
    /// generation and uniqueness, nullable name handling, and JSON serialization.
    /// </summary>
    public sealed class CredentialSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Credential model suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("default_constructor_generates_id_with_prefix", "Credential default constructor generates id with prefix", TestTags.Positive, () =>
            {
                Credential cred = new Credential();
                AssertStartsWith(Constants.CredentialIdPrefix, cred.Id);
            }));

            cases.Add(Case("default_constructor_has_default_values", "Credential default constructor has default values", TestTags.Positive, () =>
            {
                Credential cred = new Credential();
                AssertEqual(Constants.DefaultTenantId, cred.TenantId);
                AssertEqual(Constants.DefaultUserId, cred.UserId);
                AssertNull(cred.Name);
                AssertTrue(cred.Active);
            }));

            cases.Add(Case("tenant_user_constructor_sets_properties", "Credential tenant/user constructor sets properties", TestTags.Positive, () =>
            {
                Credential cred = new Credential("ten_abc", "usr_xyz");
                AssertEqual("ten_abc", cred.TenantId);
                AssertEqual("usr_xyz", cred.UserId);
            }));

            cases.Add(Case("no_token_until_one_is_issued", "A credential holds no token until the Admiral issues one", TestTags.Positive, () =>
            {
                AssertNull(new Credential().BearerToken);
            }));

            cases.Add(Case("issued_tokens_are_long_and_unique", "An issued token is unguessable, names its kind and is never issued twice", TestTags.Positive, () =>
            {
                string first = CredentialTokens.Create(CredentialKindEnum.Personal);
                string second = CredentialTokens.Create(CredentialKindEnum.Personal);
                AssertNotEqual(first, second);
                AssertTrue(first.Length >= 43, "at least 256 bits");
                AssertFalse(CredentialTokens.IsSession(first), "a personal token is no session");
                AssertTrue(CredentialTokens.IsSession(CredentialTokens.Create(CredentialKindEnum.Session)), "a session says so");
                AssertEqual(64, CredentialTokens.Hash(first).Length, "SHA-256 in hex");
            }));

            cases.Add(Case("set_id_null_throws", "Credential set id null throws", TestTags.Negative, () =>
            {
                Credential cred = new Credential();
                AssertThrows<ArgumentNullException>(() => cred.Id = null!);
            }));

            cases.Add(Case("set_id_empty_throws", "Credential set id empty throws", TestTags.Negative, () =>
            {
                Credential cred = new Credential();
                AssertThrows<ArgumentNullException>(() => cred.Id = "");
            }));

            cases.Add(Case("set_tenant_id_null_throws", "Credential set tenant id null throws", TestTags.Negative, () =>
            {
                Credential cred = new Credential();
                AssertThrows<ArgumentNullException>(() => cred.TenantId = null!);
            }));

            cases.Add(Case("set_tenant_id_empty_throws", "Credential set tenant id empty throws", TestTags.Negative, () =>
            {
                Credential cred = new Credential();
                AssertThrows<ArgumentNullException>(() => cred.TenantId = "");
            }));

            cases.Add(Case("set_user_id_null_throws", "Credential set user id null throws", TestTags.Negative, () =>
            {
                Credential cred = new Credential();
                AssertThrows<ArgumentNullException>(() => cred.UserId = null!);
            }));

            cases.Add(Case("set_user_id_empty_throws", "Credential set user id empty throws", TestTags.Negative, () =>
            {
                Credential cred = new Credential();
                AssertThrows<ArgumentNullException>(() => cred.UserId = "");
            }));

            cases.Add(Case("new_credential_has_no_value", "A new credential holds no value until one is made for it", TestTags.Positive, () =>
            {
                AssertNull(new Credential().BearerToken);
            }));

            cases.Add(Case("set_name_accepts_null", "Credential set name accepts null", TestTags.Positive, () =>
            {
                Credential cred = new Credential();
                cred.Name = "My API Key";
                AssertEqual("My API Key", cred.Name);
                cred.Name = null;
                AssertNull(cred.Name);
            }));

            cases.Add(Case("serialization_round_trip", "Credential serialization round trip", TestTags.Positive, () =>
            {
                Credential cred = new Credential("ten_test", "usr_test");
                cred.Name = "Test Credential";
                cred.Active = false;

                string json = JsonSerializer.Serialize(cred);
                Credential deserialized = JsonSerializer.Deserialize<Credential>(json)!;

                AssertEqual(cred.Id, deserialized.Id);
                AssertEqual(cred.TenantId, deserialized.TenantId);
                AssertEqual(cred.UserId, deserialized.UserId);
                AssertEqual(cred.BearerToken, deserialized.BearerToken);
                AssertEqual(cred.Name, deserialized.Name);
                AssertEqual(cred.Active, deserialized.Active);
            }));

            return new TestSuiteDescriptor(
                suiteId: "Models.Credential",
                displayName: "Credential Model",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: "Models.Credential",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Models.Credential",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
