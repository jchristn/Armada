from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_recovery_stats_request import BlackBoxRecoveryStatsRequest
from ...models.enumeration_result_of_black_box_recovery_stat import EnumerationResultOfBlackBoxRecoveryStat
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxRecoveryStatsRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    rule_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["ruleId"] = rule_id

    params["vesselId"] = vessel_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/recovery-stats/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxRecoveryStat:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxRecoveryStat.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxRecoveryStatsRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    rule_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> EnumerationResultOfBlackBoxRecoveryStat:
    """Enumerate black box recovery statistics

     POST form of GET /api/v1/blackbox/recovery-stats: ruleId, vesselId and paging come from the body,
    and querystring values override them.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        rule_id (str | Unset): Filter: ruleId
        vessel_id (str | Unset): Filter: vesselId
        body (BlackBoxRecoveryStatsRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            rule_id=rule_id,
            vessel_id=vessel_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: BlackBoxRecoveryStatsRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    rule_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> EnumerationResultOfBlackBoxRecoveryStat:
    """Enumerate black box recovery statistics

     POST form of GET /api/v1/blackbox/recovery-stats: ruleId, vesselId and paging come from the body,
    and querystring values override them.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        rule_id (str | Unset): Filter: ruleId
        vessel_id (str | Unset): Filter: vesselId
        body (BlackBoxRecoveryStatsRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            rule_id=rule_id,
            vessel_id=vessel_id,
        ),
        _parse_response,
    )
