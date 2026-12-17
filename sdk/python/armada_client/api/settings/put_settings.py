from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.server_settings import ServerSettings
from ...models.settings_update_request import SettingsUpdateRequest


def _get_kwargs(
    *,
    body: SettingsUpdateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/settings",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ServerSettings:
    if response.status_code == 200:
        response_200 = ServerSettings.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: SettingsUpdateRequest,
) -> ServerSettings:
    """Update server settings

     Accepts partial update of editable settings. Validates values and persists to settings file.
    UsageSelection changes only the members sent (omitted members keep their current values), defaults
    to Observe/FirstAvailable, supports FirstAvailable/MostRemainingAllowance/MostUsedAllowance, applies
    live, and optionally checks ExpectedUsageSelectionRevision (409 on stale revision). Concurrency
    likewise changes only the members sent, clamps each value to its bounds (the captain defaults to
    MaxCaptainConcurrency), applies live, bumps ConcurrencyRevision when an effective value changes, and
    optionally checks ExpectedConcurrencyRevision (409 with Data.Code StaleConcurrencyRevision).
    Environment overrides are read-only; Enforce is refused until capability metadata reports
    availability. Numeric bounds clamp; invalid enum/non-finite values and cross-field bounds return 400
    before mutation. UsageCapture omission/null preserves the group; a supplied object replaces it using
    defaults for omitted members. Invalid field types return 400 before mutation. UsageCapture numeric
    bounds clamp: MinimumIntervalSeconds 60..86400, ProbeTimeoutSeconds 1..300,
    MaximumConcurrentProbes/MaximumConcurrentProbesPerHost 1..64, MaximumBackoffSeconds 60..86400,
    MaximumExcerptBytes 256..65536, RawSnapshotRetentionDays 1..365, RollupRetentionDays 7..1825. Lists
    are bounded: Import.AllowedRoots, Import.ExcludedDirectoryNames and FleetActions.OfflineHarborIds
    hold at most 256 entries each (400 with Data.Code CollectionLimitExceeded otherwise);
    RepositoryHealth.ScoredCriteria and Push.Categories keep one entry per defined value. Weathertop
    (Enabled, BaseUrl, RefreshIntervalMinutes, RequestTimeoutSeconds) replaces the group when supplied
    and applies live: enabling starts fetching rate cards, disabling stops and clears them, and a
    BaseUrl change refetches; BaseUrl must be an absolute http or https URL (400 whose message names
    Weathertop BaseUrl), RefreshIntervalMinutes clamps to 5..10080 and RequestTimeoutSeconds to 1..120.

    Args:
        body (SettingsUpdateRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: SettingsUpdateRequest,
) -> ServerSettings:
    """Update server settings

     Accepts partial update of editable settings. Validates values and persists to settings file.
    UsageSelection changes only the members sent (omitted members keep their current values), defaults
    to Observe/FirstAvailable, supports FirstAvailable/MostRemainingAllowance/MostUsedAllowance, applies
    live, and optionally checks ExpectedUsageSelectionRevision (409 on stale revision). Concurrency
    likewise changes only the members sent, clamps each value to its bounds (the captain defaults to
    MaxCaptainConcurrency), applies live, bumps ConcurrencyRevision when an effective value changes, and
    optionally checks ExpectedConcurrencyRevision (409 with Data.Code StaleConcurrencyRevision).
    Environment overrides are read-only; Enforce is refused until capability metadata reports
    availability. Numeric bounds clamp; invalid enum/non-finite values and cross-field bounds return 400
    before mutation. UsageCapture omission/null preserves the group; a supplied object replaces it using
    defaults for omitted members. Invalid field types return 400 before mutation. UsageCapture numeric
    bounds clamp: MinimumIntervalSeconds 60..86400, ProbeTimeoutSeconds 1..300,
    MaximumConcurrentProbes/MaximumConcurrentProbesPerHost 1..64, MaximumBackoffSeconds 60..86400,
    MaximumExcerptBytes 256..65536, RawSnapshotRetentionDays 1..365, RollupRetentionDays 7..1825. Lists
    are bounded: Import.AllowedRoots, Import.ExcludedDirectoryNames and FleetActions.OfflineHarborIds
    hold at most 256 entries each (400 with Data.Code CollectionLimitExceeded otherwise);
    RepositoryHealth.ScoredCriteria and Push.Categories keep one entry per defined value. Weathertop
    (Enabled, BaseUrl, RefreshIntervalMinutes, RequestTimeoutSeconds) replaces the group when supplied
    and applies live: enabling starts fetching rate cards, disabling stops and clears them, and a
    BaseUrl change refetches; BaseUrl must be an absolute http or https URL (400 whose message names
    Weathertop BaseUrl), RefreshIntervalMinutes clamps to 5..10080 and RequestTimeoutSeconds to 1..120.

    Args:
        body (SettingsUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
