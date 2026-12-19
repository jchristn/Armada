namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The first credential of an installation (AG-2.6). No password and no token is known in advance: a new installation
    /// gets a generated password, and one that was upgraded with the default password gets a one-time sign-in code. The
    /// value goes to a file only this account can read, and to the caller to print. It is never logged.
    /// </summary>
    public sealed class FirstCredentialService
    {
        #region Public-Members

        /// <summary>
        /// Environment variable with the first administrator's password, read once at the first start. Captain launches
        /// strip it.
        /// </summary>
        public const string InitialAdminPasswordEnvironmentVariable = "ARMADA_INITIAL_ADMIN_PASSWORD";

        /// <summary>
        /// Environment variable with an enrollment code that the Admiral accepts once. Captain launches strip it.
        /// </summary>
        public const string EnrollmentCodeEnvironmentVariable = "ARMADA_ENROLLMENT_CODE";

        /// <summary>
        /// File in the data directory that holds the first password or code until the first sign-in.
        /// </summary>
        public const string NoticeFileName = "first-sign-in.txt";

        /// <summary>
        /// Event recorded when an administrator's sign-in was reset on the Admiral's computer.
        /// </summary>
        public const string ResetEvent = "account.sign_in_reset";

        #endregion

        #region Private-Members

        private const int _MinimumCodeLength = 20;
        private readonly string _Header = "[FirstCredentialService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly string _NoticePath;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="dataDirectory">Data directory of the Admiral.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public FirstCredentialService(DatabaseDriver database, LoggingModule logging, string dataDirectory)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            if (String.IsNullOrWhiteSpace(dataDirectory)) throw new ArgumentNullException(nameof(dataDirectory));
            _NoticePath = Path.Combine(dataDirectory, NoticeFileName);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a hostname binds only to the loopback interface.
        /// </summary>
        /// <param name="hostname">Listener hostname.</param>
        /// <returns>True for localhost, 127.0.0.0/8, and ::1.</returns>
        public static bool IsLoopbackHostname(string? hostname)
        {
            if (String.IsNullOrWhiteSpace(hostname)) return false;
            string host = hostname.Trim().Trim('[', ']');
            if (String.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)) return true;
            if (IPAddress.TryParse(host, out IPAddress? address)) return IPAddress.IsLoopback(address);
            return false;
        }

        /// <summary>
        /// Give the default administrator a way in when it has no password: the one supplied, a generated password on a new
        /// installation, or a one-time code on an upgraded one, whose earlier unused codes end. Does nothing when the account
        /// has a password, is gone, or holds a code from a reset that still works.
        /// </summary>
        /// <param name="initialPassword">Password from the environment, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What to show the operator once, or null when there is nothing to show.</returns>
        /// <exception cref="InvalidOperationException">The supplied password is too short or the former default.</exception>
        public async Task<FirstSignIn?> EnsureAsync(string? initialPassword, CancellationToken token = default)
        {
            UserMaster? user = await _Database.Users.ReadByIdAsync(Constants.DefaultUserId, token).ConfigureAwait(false);
            if (user == null || !user.Active || user.HasPassword()) return null;

            if (!String.IsNullOrEmpty(initialPassword))
            {
                if (initialPassword.Length < PasswordChangeRequest.MinimumLength || String.Equals(initialPassword, Constants.DefaultUserPassword, StringComparison.Ordinal))
                    throw new InvalidOperationException(InitialAdminPasswordEnvironmentVariable + " must be at least " + PasswordChangeRequest.MinimumLength + " characters and not the former default password.");
                await SetPasswordAsync(user, initialPassword, token).ConfigureAwait(false);
                await _Database.OneTimeCodes.DeleteUnusedAsync(user.Id, OneTimeCodeKindEnum.SignIn, token).ConfigureAwait(false);
                RemoveNotice();
                _Logging.Info(_Header + "set the first password of " + user.Email + " from " + InitialAdminPasswordEnvironmentVariable);
                return null;
            }

            FirstSignIn first = new FirstSignIn { Email = user.Email };
            if (String.Equals(user.PasswordSha256, UserMaster.PasswordDisabled, StringComparison.Ordinal))
            {
                // The code of a reset that was made while the Admiral was stopped: the person holds it, so this start must not end it.
                if ((await _Database.OneTimeCodes.EnumerateRunningAsync(user.Id, OneTimeCodeKindEnum.SignIn, DateTime.UtcNow, token).ConfigureAwait(false)).Count > 0) return null;
                await _Database.OneTimeCodes.DeleteUnusedAsync(user.Id, OneTimeCodeKindEnum.SignIn, token).ConfigureAwait(false);
                first.Code = CredentialTokens.CreateCode();
                WriteNotice("The default password of " + user.Email + " was disabled by the upgrade." + Environment.NewLine + "One-time sign-in code: " + first.Code);
                await _Database.OneTimeCodes.CreateAsync(new OneTimeCode
                {
                    TenantId = user.TenantId,
                    UserId = user.Id,
                    Kind = OneTimeCodeKindEnum.SignIn,
                    CredentialKind = CredentialKindEnum.Session,
                    CodeHash = CredentialTokens.HashCode(first.Code)
                }, token).ConfigureAwait(false);
            }
            else
            {
                // The file comes first: a password that is set and shown to nobody would lock the installation.
                first.Password = CredentialTokens.CreatePassword();
                WriteNotice("Sign in as " + user.Email + Environment.NewLine + "Password: " + first.Password);
                await SetPasswordAsync(user, first.Password, token).ConfigureAwait(false);
            }

            return first;
        }

        /// <summary>
        /// Let an administrator who lost the password in again: the password and every session of the account end, and a
        /// code signs in once within 24 hours and then sets a new password. For a caller that holds the database itself.
        /// </summary>
        /// <param name="email">The administrator's email, or null for the first administrator, or the only one when that is gone.</param>
        /// <param name="account">Account of the computer that did it, for the record.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The email and the code.</returns>
        /// <exception cref="KeyNotFoundException">No active administrator has this email.</exception>
        /// <exception cref="InvalidOperationException">Several administrators fit, so one must be named.</exception>
        public async Task<FirstSignIn> ResetAsync(string? email, string account, CancellationToken token = default)
        {
            UserMaster user = await FindAdministratorAsync(email, token).ConfigureAwait(false);
            FirstSignIn reset = new FirstSignIn { Email = user.Email, Code = CredentialTokens.CreateCode() };
            await _Database.OneTimeCodes.DeleteUnusedAsync(user.Id, OneTimeCodeKindEnum.SignIn, token).ConfigureAwait(false);
            await _Database.OneTimeCodes.CreateAsync(new OneTimeCode
            {
                TenantId = user.TenantId,
                UserId = user.Id,
                Kind = OneTimeCodeKindEnum.SignIn,
                CredentialKind = CredentialKindEnum.Session,
                CodeHash = CredentialTokens.HashCode(reset.Code),
                ExpiresUtc = DateTime.UtcNow.AddHours(24)
            }, token).ConfigureAwait(false);

            // The code comes first: a password that is gone before there is a code would lock the installation.
            if (String.Equals(user.Id, Constants.DefaultUserId, StringComparison.Ordinal)) RemoveNotice();
            user.PasswordSha256 = UserMaster.PasswordDisabled;
            user.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Users.UpdateAsync(user, token).ConfigureAwait(false);
            int ended = await UserSessions.EndAsync(_Database, null, user.TenantId, user.Id, null, token).ConfigureAwait(false);
            await _Database.Events.CreateAsync(new ArmadaEvent(ResetEvent, "The sign-in of " + user.Email + " was reset on the Admiral's computer by the account " + account + "; " + ended + " session(s) ended")
            {
                TenantId = user.TenantId,
                UserId = user.Id,
                EntityType = "user",
                EntityId = user.Id
            }, token).ConfigureAwait(false);
            _Logging.Warn(_Header + "the sign-in of " + user.Email + " was reset by the account " + account);
            return reset;
        }

        /// <summary>
        /// Register the enrollment code of the environment, once. A code that was used, or registered by an earlier start, is
        /// not registered again.
        /// </summary>
        /// <param name="code">Code from the environment, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was registered by this call.</returns>
        /// <exception cref="InvalidOperationException">The code is too short to be safe.</exception>
        public async Task<bool> RegisterEnrollmentCodeAsync(string? code, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(code)) return false;
            string trimmed = code.Trim();
            if (trimmed.Replace("-", String.Empty, StringComparison.Ordinal).Length < _MinimumCodeLength)
                throw new InvalidOperationException(EnrollmentCodeEnvironmentVariable + " must have at least " + _MinimumCodeLength + " letters and digits. Generate it, for example with: openssl rand -hex 24");
            string hash = CredentialTokens.HashCode(trimmed);
            if (await _Database.OneTimeCodes.ReadByHashAsync(hash, token).ConfigureAwait(false) != null) return false;
            UserMaster? owner = await _Database.Users.ReadByIdAsync(Constants.DefaultUserId, token).ConfigureAwait(false);
            if (owner == null || !owner.Active)
            {
                _Logging.Warn(_Header + EnrollmentCodeEnvironmentVariable + " is ignored: the default administrator does not exist or is not active");
                return false;
            }

            await _Database.OneTimeCodes.CreateAsync(new OneTimeCode
            {
                TenantId = owner.TenantId,
                UserId = owner.Id,
                Kind = OneTimeCodeKindEnum.Enrollment,
                CredentialKind = CredentialKindEnum.Personal,
                Name = "Enrolled with " + EnrollmentCodeEnvironmentVariable,
                CodeHash = hash
            }, token).ConfigureAwait(false);
            _Logging.Info(_Header + "registered the enrollment code of " + EnrollmentCodeEnvironmentVariable + "; it works once");
            return true;
        }

        /// <summary>
        /// Remove the file with the first password or code, after the administrator signed in.
        /// </summary>
        /// <param name="userId">User who signed in.</param>
        /// <returns>True when this sign-in removed it, so the password or code is written nowhere any more.</returns>
        public bool SignedIn(string? userId)
        {
            if (!String.Equals(userId, Constants.DefaultUserId, StringComparison.Ordinal) || !File.Exists(_NoticePath)) return false;
            RemoveNotice();
            return true;
        }

        #endregion

        #region Private-Methods

        private async Task<UserMaster> FindAdministratorAsync(string? email, CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(email))
            {
                List<UserMaster> named = (await _Database.Users.ReadByEmailAnyTenantAsync(email.Trim(), token).ConfigureAwait(false)).Where(IsAdministrator).ToList();
                return named.Count == 1 ? named[0] : throw new KeyNotFoundException("No active administrator of this Admiral has the email " + email.Trim() + ".");
            }

            UserMaster? first = await _Database.Users.ReadByIdAsync(Constants.DefaultUserId, token).ConfigureAwait(false);
            if (first != null && IsAdministrator(first)) return first;
            List<UserMaster> all = new List<UserMaster>();
            EnumerationQuery query = new EnumerationQuery { MaxResults = 100 };
            EnumerationResult<UserMaster> page;
            do
            {
                page = await _Database.Users.EnumerateAsync(query, token).ConfigureAwait(false);
                all.AddRange(page.Objects.Where(IsAdministrator));
            }
            while (query.MoveNext(page));
            if (all.Count == 1) return all[0];
            throw new InvalidOperationException(all.Count == 0 ? "This Admiral has no active administrator." : "Several administrators exist. Name one with --email: " + String.Join(", ", all.Select(u => u.Email)) + ".");
        }

        private static bool IsAdministrator(UserMaster user)
        {
            return user.Active && user.IsAdmin && !String.Equals(user.Id, Constants.SystemUserId, StringComparison.Ordinal);
        }

        private async Task SetPasswordAsync(UserMaster user, string password, CancellationToken token)
        {
            user.PasswordSha256 = UserMaster.ComputePasswordHash(password);
            user.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Users.UpdateAsync(user, token).ConfigureAwait(false);
        }

        private void WriteNotice(string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_NoticePath)!);
            FileStreamOptions options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

            // An existing file keeps its mode, so a new one is made.
            File.Delete(_NoticePath);
            using (FileStream stream = new FileStream(_NoticePath, options))
            using (StreamWriter writer = new StreamWriter(stream))
            {
                writer.WriteLine(text);
                writer.WriteLine("This file is deleted after the first sign-in.");
            }
        }

        private void RemoveNotice()
        {
            try
            {
                File.Delete(_NoticePath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _Logging.Warn(_Header + "could not delete " + _NoticePath + ": " + ex.Message);
            }
        }

        #endregion
    }
}
