namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;

    /// <summary>
    /// The data step of migration 173 (AG-2.6). It hashes every token of a 1.x installation and encrypts a copy for a later
    /// reveal, retires the well-known token <c>default</c>, and takes the well-known password away from
    /// <c>admin@armada</c>. A second run finds nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class CredentialHashStep : ISchemaDataStep
    {
        /// <summary>
        /// Purpose of the encrypted copies (<see cref="ISecretProtector"/>).
        /// </summary>
        internal const string Purpose = "credential";

        /// <inheritdoc />
        public string Name => "hash stored tokens and retire the default credentials";

        /// <inheritdoc />
        public int Revision => 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            UpgradeReportDetail report = new UpgradeReportDetail();
            if (await context.ColumnExistsAsync("credentials", "bearer_token", token).ConfigureAwait(false))
                await HashTokensAsync(context, report, token).ConfigureAwait(false);
            await DisableDefaultPasswordsAsync(context, report, token).ConfigureAwait(false);

            // A kept answer to a tenant creation holds a token in the clear. It is worth a day at most, so it goes.
            await context.ExecuteAsync("DELETE FROM " + HostedTenancySchema.CreateRequestsTable, _ => { }, token).ConfigureAwait(false);
            if (report.Counts.Count > 0 || report.Findings.Count > 0)
                await UpgradeReportRows.RecordAsync(context, report, token).ConfigureAwait(false);
        }

        private static async Task HashTokensAsync(SchemaStepContext context, UpgradeReportDetail report, CancellationToken token)
        {
            List<StoredClearToken> stored = await context.QueryAsync("SELECT id, bearer_token FROM credentials WHERE token_hash IS NULL",
                reader => new StoredClearToken { Id = reader.GetString(0), Value = reader.GetString(1) }, token).ConfigureAwait(false);
            List<StoredClearToken> kept = stored.Where(row => !IsWellKnown(row)).ToList();
            if (kept.Count > 0 && context.Secrets == null)
                throw new MasterKeyUnavailableException("This database holds " + kept.Count + " tokens of a 1.x release, which the upgrade encrypts with the Admiral's master key. Start the Admiral of this installation to upgrade it.");

            foreach (StoredClearToken row in stored)
            {
                bool wellKnown = IsWellKnown(row);

                // The hash of a value nobody has: the well-known token is found by nothing from here on.
                string hash = CredentialTokens.Hash(wellKnown ? CredentialTokens.Create(CredentialKindEnum.Personal) : row.Value);
                string? copy = wellKnown ? null : await context.Secrets!.ProtectAsync(Purpose, row.Id, row.Value, token).ConfigureAwait(false);
                await context.ExecuteAsync("UPDATE credentials SET token_hash = @token_hash, encrypted_token = @encrypted_token, issued_before_upgrade = @issued"
                    + (wellKnown ? ", is_protected = " + No(context) + ", active = " + No(context) : "") + " WHERE id = @id", command =>
                    {
                        SchemaStepContext.Add(command, "@token_hash", hash);
                        SchemaStepContext.Add(command, "@encrypted_token", copy);
                        SchemaStepContext.Add(command, "@issued", wellKnown ? 0 : 1);
                        SchemaStepContext.Add(command, "@id", row.Id);
                    }, token).ConfigureAwait(false);
            }

            if (kept.Count > 0)
            {
                report.Counts.Add(new UpgradeCount("tokens hashed", kept.Count));
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.TokensInBackup, UpgradeFindingSeverityEnum.Warning, "credentials",
                    "The backup taken before the upgrade holds these tokens in the clear, and they still work. Replace them with: armada token rotate --issued-before-upgrade", kept.Count));
            }

            if (stored.Count > kept.Count)
            {
                report.Counts.Add(new UpgradeCount("default tokens retired", stored.Count - kept.Count));
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.DefaultCredentialRetired, UpgradeFindingSeverityEnum.Warning, Constants.DefaultBearerToken,
                    "The bearer token \"default\" no longer works. Create a personal token for each script that used it: armada token create", stored.Count - kept.Count));
            }
        }

        private static async Task DisableDefaultPasswordsAsync(SchemaStepContext context, UpgradeReportDetail report, CancellationToken token)
        {
            List<StoredClearToken> administrators = await context.QueryAsync("SELECT id, password_sha256 FROM users WHERE LOWER(email) = '" + Constants.DefaultUserEmail.ToLowerInvariant() + "'",
                reader => new StoredClearToken { Id = reader.GetString(0), Value = reader.GetString(1) }, token).ConfigureAwait(false);
            int disabled = 0;
            foreach (StoredClearToken administrator in administrators.Where(row => PasswordHasher.MatchesDefaultPassword(row.Value)))
            {
                disabled += await context.ExecuteAsync("UPDATE users SET password_sha256 = @password WHERE id = @id", command =>
                {
                    SchemaStepContext.Add(command, "@password", UserMaster.PasswordDisabled);
                    SchemaStepContext.Add(command, "@id", administrator.Id);
                }, token).ConfigureAwait(false);
            }

            if (disabled == 0) return;
            report.Counts.Add(new UpgradeCount("default passwords disabled", disabled));
            report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.DefaultCredentialRetired, UpgradeFindingSeverityEnum.Warning, Constants.DefaultUserEmail,
                "The default password no longer works. The Admiral shows a one-time sign-in code when it starts.", disabled));
        }

        private static bool IsWellKnown(StoredClearToken row)
        {
            return String.Equals(row.Value, Constants.DefaultBearerToken, StringComparison.Ordinal);
        }

        private static string No(SchemaStepContext context)
        {
            return context.Provider == DatabaseTypeEnum.Postgresql ? "FALSE" : "0";
        }
    }
}
