namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Sign-up codes: check (rate-limited, not consumed), create (shown once), list, deactivate, redeem (atomic).
    /// </summary>
    public class SignupCodeService
    {
        private readonly OnboardingContext _Context;
        private readonly PlanService _Plans;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="plans">Plans.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public SignupCodeService(OnboardingContext context, PlanService plans)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Plans = plans ?? throw new ArgumentNullException(nameof(plans));
        }

        /// <summary>
        /// Check a code without using it. Counts against the code-check rate limit per address and per email.
        /// </summary>
        /// <param name="code">Code as typed.</param>
        /// <param name="email">Email, or null.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Result.</returns>
        /// <exception cref="OnboardingException">429 over the rate limit.</exception>
        public async Task<CodeCheckResult> CheckAsync(string? code, string? email, string? ipAddress, CancellationToken token = default)
        {
            _Context.RateLimiter.Hit(_Context.Settings.RateLimits.CodeCheck, "code:ip:" + ipAddress, String.IsNullOrWhiteSpace(email) ? null : "code:email:" + email.Trim().ToLowerInvariant());
            SignupCode? found = await FindUsableAsync(code, token).ConfigureAwait(false);
            if (found == null) return new CodeCheckResult { Valid = false };
            return new CodeCheckResult { Valid = true, PlanName = found.PlanName ?? _Context.Settings.DefaultPlan };
        }

        /// <summary>
        /// The code if it can be used now (active, not expired, uses left), else null.
        /// </summary>
        /// <param name="code">Code as typed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Code or null.</returns>
        public async Task<SignupCode?> FindUsableAsync(string? code, CancellationToken token = default)
        {
            string normalized = TokenGenerator.NormalizeCode(code);
            if (normalized.Length < 8) return null;
            SignupCode? found = await _Context.Database.SignupCodes.ReadByHashAsync(SecretHasher.Sha256(normalized), token).ConfigureAwait(false);
            if (found == null || !IsUsable(found, _Context.Now)) return null;
            return found;
        }

        /// <summary>
        /// Whether a code can be used at a time.
        /// </summary>
        /// <param name="code">Code.</param>
        /// <param name="now">Time.</param>
        /// <returns>True when usable.</returns>
        public static bool IsUsable(SignupCode code, DateTime now)
        {
            ArgumentNullException.ThrowIfNull(code);
            if (!code.Active) return false;
            if (code.MaxUses.HasValue && code.Uses >= code.MaxUses.Value) return false;
            if (code.ExpiresUtc.HasValue && code.ExpiresUtc.Value <= now) return false;
            return true;
        }

        /// <summary>
        /// Create a code. The code is returned once and only its hash is stored.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="actor">Staff member.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The code with its text.</returns>
        /// <exception cref="OnboardingException">400 for an unknown plan, MaxUses below 1 or a past expiry.</exception>
        public async Task<SignupCodeCreated> CreateAsync(CodeCreateRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            string? planName = InputRules.Optional(request.PlanName, "PlanName", 64);
            if (planName != null) await _Plans.GetAsync(planName, token).ConfigureAwait(false);
            if (request.MaxUses.HasValue && (request.MaxUses.Value < 1 || request.MaxUses.Value > 1000000)) throw OnboardingException.BadRequest("MaxUses must be 1 to 1000000, or empty for unlimited.");
            if (request.ExpiresUtc.HasValue && request.ExpiresUtc.Value.ToUniversalTime() <= _Context.Now) throw OnboardingException.BadRequest("ExpiresUtc must be in the future.");

            string text = TokenGenerator.NewSignupCode();
            SignupCodeCreated code = new SignupCodeCreated
            {
                Id = OnboardingIds.New(OnboardingIds.Code),
                CodeHash = SecretHasher.Sha256(TokenGenerator.NormalizeCode(text)),
                Label = InputRules.Optional(request.Label, "Label", 200),
                PlanName = planName,
                MaxUses = request.MaxUses,
                Uses = 0,
                ExpiresUtc = request.ExpiresUtc?.ToUniversalTime(),
                Active = true,
                CreatedUtc = _Context.Now,
                CreatedBy = actor?.Email,
                Code = text
            };
            await _Context.Database.SignupCodes.CreateAsync(code, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(null, actor ?? RequestActor.System, "code.create", code.Id + " plan " + (planName ?? _Context.Settings.DefaultPlan) + " uses " + (code.MaxUses?.ToString() ?? "unlimited"), token).ConfigureAwait(false);
            return code;
        }

        /// <summary>
        /// Every code, newest first.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Codes.</returns>
        public Task<List<SignupCode>> ListAsync(CancellationToken token = default)
        {
            return _Context.Database.SignupCodes.ListAsync(token);
        }

        /// <summary>
        /// Deactivate a code.
        /// </summary>
        /// <param name="id">Code id.</param>
        /// <param name="actor">Staff member.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">404 when not found.</exception>
        public async Task DeactivateAsync(string id, RequestActor actor, CancellationToken token = default)
        {
            if (!await _Context.Database.SignupCodes.DeactivateAsync(id, token).ConfigureAwait(false)) throw OnboardingException.NotFound("No such code.");
            await _Context.Audit.WriteAsync(null, actor, "code.deactivate", id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Use a code once (single conditional update).
        /// </summary>
        /// <param name="id">Code id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when redeemed.</returns>
        public Task<bool> RedeemAsync(string id, CancellationToken token = default)
        {
            return _Context.Database.SignupCodes.TryRedeemAsync(id, _Context.Now, token);
        }
    }
}
