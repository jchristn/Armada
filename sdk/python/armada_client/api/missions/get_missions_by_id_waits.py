from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_mission_wait_interval import EnumerationResultOfMissionWaitInterval
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["order"] = order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/waits".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfMissionWaitInterval:
    if response.status_code == 200:
        response_200 = EnumerationResultOfMissionWaitInterval.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
) -> EnumerationResultOfMissionWaitInterval:
    """Get a mission's wait intervals

     One page of the scheduling waits recorded for the mission, oldest first (order=CreatedDescending for
    newest first): the gate (MissionWaitGateEnum), when it started and ended (EndedUtc is null while the
    mission still waits on it) and the selection or blocker detail. Intervals are kept for
    Concurrency.WaitIntervalRetentionDays after they close. POST /api/v1/missions/{id}/waits/enumerate
    takes the same paging as a JSON body.

    Args:
        id (str): Mission ID (msn_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (str | Unset): CreatedAscending (default) or CreatedDescending

    """

    return client.call(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
) -> EnumerationResultOfMissionWaitInterval:
    """Get a mission's wait intervals

     One page of the scheduling waits recorded for the mission, oldest first (order=CreatedDescending for
    newest first): the gate (MissionWaitGateEnum), when it started and ended (EndedUtc is null while the
    mission still waits on it) and the selection or blocker detail. Intervals are kept for
    Concurrency.WaitIntervalRetentionDays after they close. POST /api/v1/missions/{id}/waits/enumerate
    takes the same paging as a JSON body.

    Args:
        id (str): Mission ID (msn_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (str | Unset): CreatedAscending (default) or CreatedDescending

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )
