from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_captain import EnumerationResultOfCaptain
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    login_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["loginId"] = login_id

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/captains",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfCaptain:
    if response.status_code == 200:
        response_200 = EnumerationResultOfCaptain.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    login_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfCaptain:
    """List all captains

     Returns all registered captains (AI agents) with their current state. The loginId query parameter
    returns only captains bound to that runtime login; each bound captain carries a Login summary.

    Args:
        login_id (str | Unset): Only captains bound to this runtime login (rlg_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            login_id=login_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    login_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfCaptain:
    """List all captains

     Returns all registered captains (AI agents) with their current state. The loginId query parameter
    returns only captains bound to that runtime login; each bound captain carries a Login summary.

    Args:
        login_id (str | Unset): Only captains bound to this runtime login (rlg_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            login_id=login_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
