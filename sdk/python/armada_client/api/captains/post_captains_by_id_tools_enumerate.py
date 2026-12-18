from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain_tool_access_result import CaptainToolAccessResult
from ...models.captain_tools_query import CaptainToolsQuery
from ...models.post_captains_by_id_tools_enumerate_source_kind import PostCaptainsByIdToolsEnumerateSourceKind
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: CaptainToolsQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    source_kind: PostCaptainsByIdToolsEnumerateSourceKind | Unset = UNSET,
    refresh: bool | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_source_kind: str | Unset = UNSET
    if not isinstance(source_kind, Unset):
        json_source_kind = source_kind.value

    params["sourceKind"] = json_source_kind

    params["refresh"] = refresh

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/{id}/tools/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: CaptainToolsQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    source_kind: PostCaptainsByIdToolsEnumerateSourceKind | Unset = UNSET,
    refresh: bool | Unset = UNSET,
) -> CaptainToolAccessResult:
    """Enumerate captain tools

     The POST twin of GET /api/v1/captains/{id}/tools: the query (CaptainToolsQuery: MaxResults 1 to 1000
    default 10, Skip, ContinuationToken, SourceKind, Refresh) comes from the JSON body with querystring
    values applied on top.

    Args:
        id (str): Captain ID (cpt_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        source_kind (PostCaptainsByIdToolsEnumerateSourceKind | Unset): Filter: sourceKind
        refresh (bool | Unset): Filter: refresh
        body (CaptainToolsQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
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
    body: CaptainToolsQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    source_kind: PostCaptainsByIdToolsEnumerateSourceKind | Unset = UNSET,
    refresh: bool | Unset = UNSET,
) -> CaptainToolAccessResult:
    """Enumerate captain tools

     The POST twin of GET /api/v1/captains/{id}/tools: the query (CaptainToolsQuery: MaxResults 1 to 1000
    default 10, Skip, ContinuationToken, SourceKind, Refresh) comes from the JSON body with querystring
    values applied on top.

    Args:
        id (str): Captain ID (cpt_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        source_kind (PostCaptainsByIdToolsEnumerateSourceKind | Unset): Filter: sourceKind
        refresh (bool | Unset): Filter: refresh
        body (CaptainToolsQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            source_kind=source_kind,
            refresh=refresh,
        ),
        _parse_response,
    )
