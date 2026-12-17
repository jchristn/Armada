from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_workspace_active_mission import EnumerationResultOfWorkspaceActiveMission
from ...types import UNSET, Unset


def _get_kwargs(
    vessel_id: str,
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/workspace/vessels/{vessel_id}/active-missions".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfWorkspaceActiveMission:
    if response.status_code == 200:
        response_200 = EnumerationResultOfWorkspaceActiveMission.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfWorkspaceActiveMission:
    """List workspace active missions

     One page of the vessel's active missions (Pending, Assigned, InProgress, Review, Testing), newest
    first, each with the scoped files parsed from its description (at most 256; ScopedFileCount is the
    full count). Read from the database one bounded page per status. Querystring: maxResults (1 to 1000,
    default 10), skip, continuationToken.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    vessel_id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfWorkspaceActiveMission:
    """List workspace active missions

     One page of the vessel's active missions (Pending, Assigned, InProgress, Review, Testing), newest
    first, each with the scoped files parsed from its description (at most 256; ScopedFileCount is the
    full count). Read from the database one bounded page per status. Querystring: maxResults (1 to 1000,
    default 10), skip, continuationToken.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
