from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_vessel import EnumerationResultOfVessel
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    fleet_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["fleetId"] = fleet_id

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfVessel:
    if response.status_code == 200:
        response_200 = EnumerationResultOfVessel.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    fleet_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfVessel:
    """List all vessels

     Returns all registered vessels (git repositories), optionally filtered by fleet.

    Args:
        fleet_id (str | Unset): Filter by fleet ID
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            fleet_id=fleet_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    fleet_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfVessel:
    """List all vessels

     Returns all registered vessels (git repositories), optionally filtered by fleet.

    Args:
        fleet_id (str | Unset): Filter by fleet ID
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            fleet_id=fleet_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
