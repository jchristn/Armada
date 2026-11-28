# Armada.Client 1.6.0 migration

Armada.Client 1.6.0 adds multiple harness logins. Nothing is removed or renamed: code written for 1.5.0 compiles and
behaves the same. Every new request field is optional, and leaving it unset reproduces 1.5.0 routing.

## New sub-client: `client.RuntimeLogins`

A runtime login is one vendor account for one harness (Claude Code, Codex, Gemini, Antigravity and others) on one
host. Captains bound to a login run as that account.

| Call | Route |
|---|---|
| `ListAsync(RuntimeLoginQuery?)` | `GET /api/v1/runtime-logins` |
| `EnumerateAsync(RuntimeLoginQuery?)` | `POST /api/v1/runtime-logins/enumerate` |
| `GetSummaryAsync(RuntimeLoginQuery?)` | `GET /api/v1/runtime-logins/summary` (filters only; returns `RuntimeLoginOverview`) |
| `GetSummaryAsync(RuntimeLoginQuery?)` | `GET /api/v1/runtime-logins/summary` (filters only; returns `RuntimeLoginOverview`) |
| `GetAsync(id)` | `GET /api/v1/runtime-logins/{id}` |
| `CreateAsync(RuntimeLoginRequest)` | `POST /api/v1/runtime-logins` |
| `UpdateAsync(id, RuntimeLoginRequest)` | `PUT /api/v1/runtime-logins/{id}` |
| `DeleteAsync(id, replacementLoginId, unbind)` | `DELETE /api/v1/runtime-logins/{id}` |
| `VerifyAsync(id)` | `POST /api/v1/runtime-logins/{id}/verify` |
| `GetSignInAsync(id)` | `GET /api/v1/runtime-logins/{id}/sign-in` |
| `GetUsageAsync(id)` | `GET /api/v1/runtime-logins/{id}/usage` |
| `GetCaptainsAsync(id, pageNumber, pageSize)` | `GET /api/v1/runtime-logins/{id}/captains` |
| `DiscoverAsync(harborId)` | `GET /api/v1/runtime-logins/discover` |
| `AdoptAsync(RuntimeLoginAdoptRequest)` | `POST /api/v1/runtime-logins/adopt` |
| `ImportAsync(id, RuntimeLoginImportRequest?)` | `POST /api/v1/runtime-logins/{id}/import` |
| `SetApiKeyAsync(id, apiKey)` | `PUT /api/v1/runtime-logins/{id}/api-key` |
| `DrainAsync(id)` | `POST /api/v1/runtime-logins/{id}/drain` |

The API key is write-only: `SetApiKeyAsync` and the `ApiKey` field of `RuntimeLoginRequest` send it once, and
responses carry only `HasApiKey` and `ApiKeyPreview`.

```csharp
using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions("http://127.0.0.1:7890") { ApiKey = key });

RuntimeLogin? login = await client.RuntimeLogins.CreateAsync(new RuntimeLoginRequest
{
    Name = "personal",
    Runtime = AgentRuntimeEnum.ClaudeCode,
    ConfigDirectory = "~/.armada/logins/personal"
});
RuntimeLoginSignIn? signIn = await client.RuntimeLogins.GetSignInAsync(login!.Id);
// Run the command on the host, sign in as personal@example.com, then:
RuntimeLogin? verified = await client.RuntimeLogins.VerifyAsync(login.Id);
```

## Captain targets

`DispatchRequest` gains `CaptainTarget`, plus `RequestedCaptainId` and `Tier`, which the REST API accepted in 1.5.0
but the SDK did not expose. `VoyageCreateRequest` gains `CaptainTarget`, a default for every mission that names
neither its own target nor a requested captain. `CaptainAssignmentOverride` (already on `VoyageCreateRequest`) carries
`LoginId`, `Runtime`, `Model`, `Strategy` and `StrictCaptain`.

```csharp
// Lowest usage Claude Code for every mission in the voyage.
VoyageCreateRequest voyage = new VoyageCreateRequest
{
    Title = "Refactor",
    VesselId = vesselId,
    CaptainTarget = new CaptainTarget
    {
        Kind = CaptainTargetKindEnum.Runtime,
        Runtime = AgentRuntimeEnum.ClaudeCode,
        Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance
    }
};
```

`client.CaptainSelection.PreviewAsync(CaptainTargetPreviewRequest)` (`POST /api/v1/captain-selection/preview`)
shows who would run a target right now, and the runner-up, without creating a mission. The 1.5.0
`PreviewAsync(missionId, ...)` overload is unchanged.

## Captains and events

`Captain.LoginId` names the bound login, and captain reads carry a `Login` summary (name, runtime, host, account
email per the server's identity display setting, status). `client.Captains.ListAsync` accepts a `loginId` filter.
`EntityChangedEvent.LoginId` is set on `captain.changed`. `ArmadaEventTypes.LoginChanged` (`login.changed`) and
`ArmadaEventTypes.LoginDeleted` (`login.deleted`) name the new login events.
