namespace Armada.Core.Services.Authority
{
    using Armada.Core.Enums;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// The sentence that states each kind of scope. Kinds that widen each other, such as a fleet and a vessel, share one.
    /// </summary>
    internal static class AuthorityLimitText
    {
        internal static string SentenceFor(AuthorityScopeKindEnum kind)
        {
            switch (kind)
            {
                case AuthorityScopeKindEnum.Fleet:
                case AuthorityScopeKindEnum.Vessel: return ServerMessages.AuthorityPlaces;
                case AuthorityScopeKindEnum.Captain:
                case AuthorityScopeKindEnum.Login:
                case AuthorityScopeKindEnum.Runtime: return ServerMessages.AuthorityCaptains;
                case AuthorityScopeKindEnum.Model: return ServerMessages.AuthorityModels;
                case AuthorityScopeKindEnum.Tier: return ServerMessages.AuthorityTiers;
                case AuthorityScopeKindEnum.Pipeline: return ServerMessages.AuthorityPipelines;
                case AuthorityScopeKindEnum.Duty: return ServerMessages.AuthorityDuties;
                case AuthorityScopeKindEnum.LandingMode: return ServerMessages.AuthorityLandingModes;
                case AuthorityScopeKindEnum.Subtree: return ServerMessages.AuthorityTeams;
                default: return ServerMessages.AuthorityOther;
            }
        }

        internal static string? AnyOf(string sentence)
        {
            switch (sentence)
            {
                case ServerMessages.AuthorityPlaces: return ServerMessages.AuthorityAnyPlace;
                case ServerMessages.AuthorityCaptains: return ServerMessages.AuthorityAnyCaptain;
                case ServerMessages.AuthorityPipelines: return ServerMessages.AuthorityAnyPipeline;
                case ServerMessages.AuthorityChannels: return ServerMessages.AuthorityAnyChannel;
                case ServerMessages.AuthorityDuties: return ServerMessages.AuthorityAnyDuty;
                default: return null;
            }
        }
    }
}
