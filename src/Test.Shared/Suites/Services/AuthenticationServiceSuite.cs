namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for <see cref="AuthenticationService"/>: bearer-token, session-token, API-key,
    /// and username/password credential authentication over a live SQLite store. Positive cases
    /// assert successful authentication and priority ordering; negative cases assert rejection of
    /// invalid tokens, inactive users/credentials, wrong keys, wrong passwords, unknown emails,
    /// and missing headers. The audit adds an inactive-user credential rejection path.
    /// </summary>
    public sealed class AuthenticationServiceSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the AuthenticationService suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            // ----- Bearer token -----

            cases.Add(CaseAsync("bearer_valid_token_authenticated", "AuthenticateAsync BearerToken ValidToken ReturnsAuthenticated", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    AuthFixtureResult entities = await CreateTestEntitiesAsync(db);

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateAsync("Bearer " + entities.BearerToken, null);

                    AssertTrue(ctx.IsAuthenticated, "Should be authenticated");
                    AssertEqual(entities.TenantId, ctx.TenantId);
                    AssertEqual(entities.UserId, ctx.UserId);
                    AssertEqual("Bearer", ctx.AuthMethod);
                }
            }));

            cases.Add(CaseAsync("bearer_invalid_token_unauthenticated", "AuthenticateAsync BearerToken InvalidToken ReturnsUnauthenticated", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    await CreateTestEntitiesAsync(db);

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateAsync("Bearer invalidtoken", null);

                    AssertFalse(ctx.IsAuthenticated, "Should not be authenticated with invalid token");
                }
            }));

            cases.Add(CaseAsync("bearer_inactive_user_unauthenticated", "AuthenticateAsync BearerToken InactiveUser ReturnsUnauthenticated", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    AuthFixtureResult entities = await CreateTestEntitiesAsync(db, userActive: false);

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateAsync("Bearer " + entities.BearerToken, null);

                    AssertFalse(ctx.IsAuthenticated, "Should not be authenticated with inactive user");
                }
            }));

            cases.Add(CaseAsync("bearer_inactive_credential_unauthenticated", "AuthenticateAsync BearerToken InactiveCredential ReturnsUnauthenticated", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    AuthFixtureResult entities = await CreateTestEntitiesAsync(db, credentialActive: false);

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateAsync("Bearer " + entities.BearerToken, null);

                    AssertFalse(ctx.IsAuthenticated, "Should not be authenticated with inactive credential");
                }
            }));

            // ----- Session token (X-Token) -----

            cases.Add(CaseAsync("session_valid_token_authenticated", "AuthenticateAsync SessionToken ValidToken ReturnsAuthenticated", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    AuthFixtureResult entities = await CreateTestEntitiesAsync(db);

                    Credential session = await Credentials(db).OpenSessionAsync(entities.TenantId, entities.UserId, CredentialClientEnum.Cli);
                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateAsync(null, session.BearerToken);

                    AssertTrue(ctx.IsAuthenticated, "Should be authenticated with valid session token");
                    AssertEqual(entities.TenantId, ctx.TenantId);
                    AssertEqual(entities.UserId, ctx.UserId);
                    AssertEqual("Session", ctx.AuthMethod);
                    AssertEqual(CredentialKindEnum.Session, ctx.CredentialKind);
                    AssertEqual(CredentialClientEnum.Cli, ctx.CredentialClient);

                    session.Active = false;
                    await db.Credentials.UpdateAsync(session);
                    AssertFalse((await svc.AuthenticateAsync(null, session.BearerToken)).IsAuthenticated, "an ended session is refused");
                }
            }));

            cases.Add(CaseAsync("expired_credential_unauthenticated", "A credential past its expiry is refused", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    AuthFixtureResult entities = await CreateTestEntitiesAsync(testDb.Driver);
                    Credential expired = new Credential(entities.TenantId, entities.UserId)
                    {
                        BearerToken = CredentialTokens.Create(CredentialKindEnum.Personal),
                        ExpiresUtc = DateTime.UtcNow.AddMinutes(-1)
                    };
                    await testDb.Driver.Credentials.CreateAsync(expired);
                    AssertFalse((await CreateService(testDb.Driver).AuthenticateAsync("Bearer " + expired.BearerToken, null)).IsAuthenticated);
                }
            }));

            cases.Add(CaseAsync("harbor_credential_carries_no_admin_right", "A Harbor credential of a global administrator is no administrator", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    Credential harbor = await Credentials(testDb.Driver).CreateAsync(Constants.DefaultTenantId, Constants.DefaultUserId, CredentialKindEnum.Harbor, null, "hbr_one");
                    AuthContext ctx = await CreateService(testDb.Driver).AuthenticateAsync("Bearer " + harbor.BearerToken, null);
                    AssertTrue(ctx.IsAuthenticated);
                    AssertFalse(ctx.IsAdmin || ctx.IsTenantAdmin, "no administrator right");
                    AssertEqual("hbr_one", ctx.CredentialScope);
                }
            }));

            cases.Add(CaseAsync("former_default_token_and_password_open_nothing", "The token 'default' and the password 'password' of 1.x are refused", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    AuthenticationService svc = CreateService(testDb.Driver);
                    AssertFalse((await svc.AuthenticateAsync("Bearer " + Constants.DefaultBearerToken, null)).IsAuthenticated, "token");
                    AssertFalse((await svc.AuthenticateWithCredentialsAsync(Constants.DefaultTenantId, Constants.DefaultUserEmail, Constants.DefaultUserPassword)).IsAuthenticated, "password");
                }
            }));

            cases.Add(CaseAsync("session_invalid_token_unauthenticated", "AuthenticateAsync SessionToken InvalidToken ReturnsUnauthenticated", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    await CreateTestEntitiesAsync(db);

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateAsync(null, "garbage-session-token");

                    AssertFalse(ctx.IsAuthenticated, "Should not be authenticated with garbage session token");
                }
            }));

            // ----- No auth headers -----

            cases.Add(CaseAsync("no_headers_unauthenticated", "AuthenticateAsync NoHeaders ReturnsUnauthenticated", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateAsync(null, null);

                    AssertFalse(ctx.IsAuthenticated, "Should not be authenticated with no headers");
                }
            }));

            // ----- AuthenticateWithCredentialsAsync -----

            cases.Add(CaseAsync("credentials_valid_authenticated", "AuthenticateWithCredentialsAsync ValidCredentials ReturnsAuthenticated", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    string password = "secretPassword123";
                    AuthFixtureResult entities = await CreateTestEntitiesAsync(db, password: password);

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateWithCredentialsAsync(entities.TenantId, "test@example.com", password);

                    AssertTrue(ctx.IsAuthenticated, "Should be authenticated with correct credentials");
                    AssertEqual(entities.TenantId, ctx.TenantId);
                    AssertEqual(entities.UserId, ctx.UserId);
                    AssertEqual("Credentials", ctx.AuthMethod);
                }
            }));

            cases.Add(CaseAsync("credentials_wrong_password_unauthenticated", "AuthenticateWithCredentialsAsync WrongPassword ReturnsUnauthenticated", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    AuthFixtureResult entities = await CreateTestEntitiesAsync(db, password: "correctPassword");

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateWithCredentialsAsync(entities.TenantId, "test@example.com", "wrongPassword");

                    AssertFalse(ctx.IsAuthenticated, "Should not be authenticated with wrong password");
                }
            }));

            cases.Add(CaseAsync("credentials_unknown_email_unauthenticated", "AuthenticateWithCredentialsAsync UnknownEmail ReturnsUnauthenticated", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    AuthFixtureResult entities = await CreateTestEntitiesAsync(db);

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateWithCredentialsAsync(entities.TenantId, "unknown@example.com", "password");

                    AssertFalse(ctx.IsAuthenticated, "Should not be authenticated with unknown email");
                }
            }));

            // Audit addition: credentials for an inactive user are rejected (confirmed against source).

            cases.Add(CaseAsync("credentials_inactive_user_unauthenticated", "AuthenticateWithCredentialsAsync InactiveUser ReturnsUnauthenticated", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    string password = "secretPassword123";
                    AuthFixtureResult entities = await CreateTestEntitiesAsync(db, password: password, userActive: false);

                    AuthenticationService svc = CreateService(db);
                    AuthContext ctx = await svc.AuthenticateWithCredentialsAsync(entities.TenantId, "test@example.com", password);

                    AssertFalse(ctx.IsAuthenticated, "Should not be authenticated when the user is inactive");
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.AuthenticationService",
                displayName: "AuthenticationService",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static AuthenticationService CreateService(
            DatabaseDriver db)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;


            return new AuthenticationService(db, logging);
        }

        private static CredentialService Credentials(DatabaseDriver db)
        {
            return new CredentialService(db, new SecretProtector(new MasterKeyProvider(null, "test", Path.Combine(TestTemp.NewDirectory("auth-key"), "master.key"))));
        }

        private static async Task<AuthFixtureResult> CreateTestEntitiesAsync(
            DatabaseDriver db,
            string? password = null,
            bool userActive = true,
            bool credentialActive = true)
        {
            password ??= "password";

            TenantMetadata tenant = new TenantMetadata("Test Tenant");
            await db.Tenants.CreateAsync(tenant);

            UserMaster user = new UserMaster(tenant.Id, "test@example.com", password);
            user.Active = userActive;
            await db.Users.CreateAsync(user);

            Credential credential = TestAdmin.NewCredential(tenant.Id, user.Id);
            credential.Active = credentialActive;
            await db.Credentials.CreateAsync(credential);

            return new AuthFixtureResult
            {
                TenantId = tenant.Id,
                UserId = user.Id,
                BearerToken = credential.BearerToken!
            };
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.AuthenticationService",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion

        #region Private-Types

        private sealed class AuthFixtureResult
        {
            public string TenantId { get; set; } = String.Empty;

            public string UserId { get; set; } = String.Empty;

            public string BearerToken { get; set; } = String.Empty;
        }

        #endregion
    }
}
