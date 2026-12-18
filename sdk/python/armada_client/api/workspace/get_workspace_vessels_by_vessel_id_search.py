from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_search_result import WorkspaceSearchResult
from ...types import UNSET, Unset


def _get_kwargs(
    vessel_id: str,
    *,
    q: str,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["q"] = q

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/workspace/vessels/{vessel_id}/search".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkspaceSearchResult:
    if response.status_code == 200:
        response_200 = WorkspaceSearchResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    q: str,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> WorkspaceSearchResult:
    """Search one workspace

     Searches text files in the vessel working tree and returns line-level matches.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        q (str): Search text query
        max_results (int | Unset): Maximum number of matches to return
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
            q=q,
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
    q: str,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> WorkspaceSearchResult:
    """Search one workspace

     Searches text files in the vessel working tree and returns line-level matches.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        q (str): Search text query
        max_results (int | Unset): Maximum number of matches to return
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            q=q,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
