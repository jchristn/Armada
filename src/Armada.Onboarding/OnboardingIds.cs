namespace Armada.Onboarding
{
    using PrettyId;

    /// <summary>
    /// ID prefixes and generation (K-sortable, 24 random characters after the prefix). Thread-safe.
    /// </summary>
    public static class OnboardingIds
    {
        /// <summary>Account.</summary>
        public const string Account = "acc_";
        /// <summary>Admiral.</summary>
        public const string Admiral = "adm_";
        /// <summary>Pending sign-up.</summary>
        public const string PendingSignup = "psu_";
        /// <summary>Sign-up code.</summary>
        public const string Code = "cod_";
        /// <summary>Plan.</summary>
        public const string Plan = "pln_";
        /// <summary>Subscription.</summary>
        public const string Subscription = "sub_";
        /// <summary>Invoice mirror.</summary>
        public const string Invoice = "inv_";
        /// <summary>Support case.</summary>
        public const string SupportCase = "sup_";
        /// <summary>Support message.</summary>
        public const string SupportMessage = "sum_";
        /// <summary>Support attachment.</summary>
        public const string SupportAttachment = "sat_";
        /// <summary>Deletion request.</summary>
        public const string Deletion = "del_";
        /// <summary>Audit entry.</summary>
        public const string Audit = "aud_";
        /// <summary>Staff user.</summary>
        public const string Staff = "stf_";
        /// <summary>Portal session.</summary>
        public const string Session = "ses_";
        /// <summary>Invitation.</summary>
        public const string Invitation = "ivt_";
        /// <summary>One-time token.</summary>
        public const string Token = "tok_";

        private static readonly IdGenerator _Generator = new IdGenerator();

        /// <summary>
        /// New id with a prefix.
        /// </summary>
        /// <param name="prefix">Prefix such as acc_.</param>
        /// <returns>Id.</returns>
        public static string New(string prefix)
        {
            return _Generator.GenerateKSortable(prefix, 24);
        }
    }
}
