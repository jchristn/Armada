from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain_tool_access_result import CaptainToolAccessResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    source_kind: str | Unset = UNSET,
    refresh: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["sourceKind"] = source_kind

    params["refresh"] = refresh

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/captains/{id}/tools".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> CaptainToolAccessResult:
    if response.status_code == 200:
        response_200 = CaptainToolAccessResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    source_kind: str | Unset = UNSET,
    refresh: bool | Unset = UNSET,
) -> CaptainToolAccessResult:
    """Describe captain tools

     Returns the runtime-visible tool sources (Servers, at most 256) and tool counts for the selected
    captain, with runtime-specific availability notes, and one page of its named tools (Tools: an
    EnumerationResult ordered by source kind, source, and name). Querystring: maxResults (1 to 1000,
    default 10), skip, continuationToken, sourceKind (McpServer, RuntimeBuiltIn, or Internal), refresh
    (true probes again; otherwise a snapshot from the last 60 seconds is reused so paging does not probe
    again).

    Args:
        id (str): Captain ID (cpt_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        source_kind (str | Unset): Only tools of this source kind: McpServer, RuntimeBuiltIn, or
            Internal
        refresh (bool | Unset): true to probe the runtime again instead of reusing the recent
            snapshot

    """

    return client.call(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            source_kind=source_kind,
            refresh=refresh,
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
    source_kind: str | Unset = UNSET,
    refresh: bool | Unset = UNSET,
) -> CaptainToolAccessResult:
    """Describe captain tools

     Returns the runtime-visible tool sources (Servers, at most 256) and tool counts for the selected
    captain, with runtime-specific availability notes, and one page of its named tools (Tools: an
    EnumerationResult ordered by source kind, source, and name). Querystring: maxResults (1 to 1000,
    default 10), skip, continuationToken, sourceKind (McpServer, RuntimeBuiltIn, or Internal), refresh
    (true probes again; otherwise a snapshot from the last 60 seconds is reused so paging does not probe
    again).

    Args:
        id (str): Captain ID (cpt_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        source_kind (str | Unset): Only tools of this source kind: McpServer, RuntimeBuiltIn, or
            Internal
        refresh (bool | Unset): true to probe the runtime again instead of reusing the recent
            snapshot

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            source_kind=source_kind,
            refresh=refresh,
        ),
        _parse_response,
    )
