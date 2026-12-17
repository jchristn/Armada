from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_black_box_recovery_stat import EnumerationResultOfBlackBoxRecoveryStat
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    rule_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["ruleId"] = rule_id

    params["vesselId"] = vessel_id

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/recovery-stats",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxRecoveryStat:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxRecoveryStat.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    rule_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfBlackBoxRecoveryStat:
    """Get black box recovery statistics

     One page of recovery path statistics over the caller's confirmed recovery runs (a user's own runs, a
    tenant admin's tenant, an admin's every tenant), grouped by rule and path and paged in the database,
    most runs first: runs, succeeded (the mission completed afterwards), failed (it failed, was
    cancelled or was captured again, or a step failed), pending, expired (nothing terminal within 7
    days) and successRate (succeeded over settled runs). The advisor uses the rates to break ties
    between equally weighted paths.

    Args:
        rule_id (str | Unset): Rule filter, for example BBX-LAND-001
        vessel_id (str | Unset): Vessel filter (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            rule_id=rule_id,
            vessel_id=vessel_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    rule_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfBlackBoxRecoveryStat:
    """Get black box recovery statistics

     One page of recovery path statistics over the caller's confirmed recovery runs (a user's own runs, a
    tenant admin's tenant, an admin's every tenant), grouped by rule and path and paged in the database,
    most runs first: runs, succeeded (the mission completed afterwards), failed (it failed, was
    cancelled or was captured again, or a step failed), pending, expired (nothing terminal within 7
    days) and successRate (succeeded over settled runs). The advisor uses the rates to break ties
    between equally weighted paths.

    Args:
        rule_id (str | Unset): Rule filter, for example BBX-LAND-001
        vessel_id (str | Unset): Vessel filter (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            rule_id=rule_id,
            vessel_id=vessel_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
