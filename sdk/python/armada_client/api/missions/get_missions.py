from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_mission import EnumerationResultOfMission
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["status"] = status

    params["vesselId"] = vessel_id

    params["captainId"] = captain_id

    params["voyageId"] = voyage_id

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfMission:
    if response.status_code == 200:
        response_200 = EnumerationResultOfMission.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfMission:
    """List all missions

     Returns all missions, filterable by status, vesselId, captainId, or voyageId.

    Args:
        status (str | Unset): Filter by mission status (Pending, Assigned, InProgress,
            WorkProduced, Testing, Review, Complete, Failed, LandingFailed, Cancelled)
        vessel_id (str | Unset): Filter by vessel ID
        captain_id (str | Unset): Filter by captain ID
        voyage_id (str | Unset): Filter by voyage ID
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            status=status,
            vessel_id=vessel_id,
            captain_id=captain_id,
            voyage_id=voyage_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfMission:
    """List all missions

     Returns all missions, filterable by status, vesselId, captainId, or voyageId.

    Args:
        status (str | Unset): Filter by mission status (Pending, Assigned, InProgress,
            WorkProduced, Testing, Review, Complete, Failed, LandingFailed, Cancelled)
        vessel_id (str | Unset): Filter by vessel ID
        captain_id (str | Unset): Filter by captain ID
        voyage_id (str | Unset): Filter by voyage ID
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            status=status,
            vessel_id=vessel_id,
            captain_id=captain_id,
            voyage_id=voyage_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
