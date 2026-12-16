namespace Armada.Onboarding.Settings
{
    using System;

    /// <summary>
    /// Rate limits for the public and abuse-prone endpoints. Counters are kept in memory per replica.
    /// </summary>
    public class RateLimitSettings
    {
        /// <summary>
        /// Sign-in attempts per client address and per email (staff sign-in included). Default 10 per 15 minutes.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public RateLimitRule SignIn
        {
            get { return _SignIn; }
            set { _SignIn = value ?? throw new ArgumentNullException(nameof(SignIn)); }
        }

        /// <summary>
        /// Sign-ups and verification resends per client address and per email. Default 5 per hour.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public RateLimitRule Signup
        {
            get { return _Signup; }
            set { _Signup = value ?? throw new ArgumentNullException(nameof(Signup)); }
        }

        /// <summary>
        /// Sign-up code checks per client address and per email. Default 10 per 15 minutes.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public RateLimitRule CodeCheck
        {
            get { return _CodeCheck; }
            set { _CodeCheck = value ?? throw new ArgumentNullException(nameof(CodeCheck)); }
        }

        /// <summary>
        /// Password reset requests per client address and per email. Default 5 per hour.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public RateLimitRule PasswordForgot
        {
            get { return _PasswordForgot; }
            set { _PasswordForgot = value ?? throw new ArgumentNullException(nameof(PasswordForgot)); }
        }

        /// <summary>
        /// Support cases opened per user. Default 10 per hour.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public RateLimitRule SupportCase
        {
            get { return _SupportCase; }
            set { _SupportCase = value ?? throw new ArgumentNullException(nameof(SupportCase)); }
        }

        private RateLimitRule _SignIn = new RateLimitRule(10, 900);
        private RateLimitRule _Signup = new RateLimitRule(5, 3600);
        private RateLimitRule _CodeCheck = new RateLimitRule(10, 900);
        private RateLimitRule _PasswordForgot = new RateLimitRule(5, 3600);
        private RateLimitRule _SupportCase = new RateLimitRule(10, 3600);
    }
}
