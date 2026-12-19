namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Voltaic.A2A;
    using VoltaicCard = Voltaic.A2A.AgentCard;

    /// <summary>
    /// The card an employee serves over A2A (AG-4.5, AG-4.6): the card of AG-3.10 in Voltaic's form, with the bindings
    /// a2a.bindings turns on, a bearer security scheme, and the tenant key's signature. A signed card is kept until the
    /// unsigned card or the tenant's active key changes, so that a card changes, and its ETag with it, only with a revision
    /// or a rotation. Thread safe.
    /// </summary>
    internal sealed class A2ACardBuilder
    {
        private const string _BearerScheme = "bearer";
        private readonly AgentCardService _Cards;
        private readonly A2ACardSigning _Signing;
        private readonly ArmadaSettings _Settings;
        private readonly ConcurrentDictionary<string, SignedCard> _Signed = new ConcurrentDictionary<string, SignedCard>(StringComparer.Ordinal);

        internal A2ACardBuilder(AgentCardService cards, A2ACardSigning signing, ArmadaSettings settings)
        {
            _Cards = cards ?? throw new ArgumentNullException(nameof(cards));
            _Signing = signing ?? throw new ArgumentNullException(nameof(signing));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        // The address the key set of a tenant is served at.
        internal string KeySetUrl(string tenantId)
        {
            return _Cards.BaseUrl + "/a2a/" + Uri.EscapeDataString(tenantId) + A2AHost.KeySetPath;
        }

        internal async Task<VoltaicCard> BuildAsync(Employee employee, bool extended, CancellationToken token)
        {
            string tenantId = employee.TenantId ?? Constants.DefaultTenantId;
            AgentCardDetail detail = await _Cards.GenerateAsync(employee, extended, token).ConfigureAwait(false);
            VoltaicCard card = JsonSerializer.Deserialize<VoltaicCard>(AgentCardService.ToJson(detail.Card), A2AJson.DefaultOptions) ?? new VoltaicCard();
            List<string> bindings = _Settings.A2A.Bindings.Count == 0 ? new List<string> { A2ASettings.JsonRpcBinding, A2ASettings.HttpJsonBinding } : _Settings.A2A.Bindings;
            card.SupportedInterfaces = card.SupportedInterfaces.Where(i => bindings.Contains(i.ProtocolBinding, StringComparer.OrdinalIgnoreCase)).ToList();
            card.Capabilities = new AgentCapabilities { Streaming = true, PushNotifications = true, ExtendedAgentCard = true };
            card.SecuritySchemes = new Dictionary<string, SecurityScheme>
            {
                [_BearerScheme] = new SecurityScheme { HttpAuthSecurityScheme = new HttpAuthSecurityScheme { Scheme = "Bearer", Description = "An Armada session or personal token of the employee's tenant, or a peer's credential." } }
            };
            card.SecurityRequirements = new List<SecurityRequirement> { new SecurityRequirement { Schemes = new Dictionary<string, List<string>> { [_BearerScheme] = new List<string>() } } };
            card.Signatures = null;

            string unsigned = JsonSerializer.Serialize(card, A2AJson.DefaultOptions);
            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(unsigned)));
            List<A2ASigningKey> keys = await _Signing.ValidKeysAsync(tenantId, token).ConfigureAwait(false);
            string activeKey = keys.FirstOrDefault(k => k.State == Core.Enums.A2ASigningKeyStateEnum.Active)?.Id ?? String.Empty;
            string cacheKey = employee.Id + (extended ? ":x" : ":p");
            if (activeKey.Length > 0 && _Signed.TryGetValue(cacheKey, out SignedCard? known) && known.Hash == hash && known.KeyId == activeKey)
                return JsonSerializer.Deserialize<VoltaicCard>(known.Json, A2AJson.DefaultOptions)!;

            await _Signing.SignAsync(tenantId, card, KeySetUrl(tenantId), token).ConfigureAwait(false);
            string keyId = card.Signatures?.LastOrDefault() == null ? activeKey : (await _Signing.ValidKeysAsync(tenantId, token).ConfigureAwait(false)).First(k => k.State == Core.Enums.A2ASigningKeyStateEnum.Active).Id;
            _Signed[cacheKey] = new SignedCard(hash, keyId, JsonSerializer.Serialize(card, A2AJson.DefaultOptions));
            return card;
        }

        private sealed class SignedCard
        {
            internal SignedCard(string hash, string keyId, string json)
            {
                Hash = hash;
                KeyId = keyId;
                Json = json;
            }

            internal string Hash { get; }

            internal string KeyId { get; }

            internal string Json { get; }
        }
    }
}
