from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain_tool_access_result import CaptainToolAccessResult
from ...models.captain_tools_query import CaptainToolsQuery
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: CaptainToolsQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/{id}/tools/enumerate".format(
            id=quote(str(id), safe=""),
        ),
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
) -> CaptainToolAccessResult:
    """Enumerate captain tools

     The POST twin of GET /api/v1/captains/{id}/tools: the query (CaptainToolsQuery: MaxResults 1 to 1000
    default 10, Skip, ContinuationToken, SourceKind, Refresh) comes from the JSON body with querystring
    values applied on top.

    Args:
        id (str): Captain ID (cpt_ prefix)
        body (CaptainToolsQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: CaptainToolsQuery | Unset = UNSET,
) -> CaptainToolAccessResult:
    """Enumerate captain tools

     The POST twin of GET /api/v1/captains/{id}/tools: the query (CaptainToolsQuery: MaxResults 1 to 1000
    default 10, Skip, ContinuationToken, SourceKind, Refresh) comes from the JSON body with querystring
    values applied on top.

    Args:
        id (str): Captain ID (cpt_ prefix)
        body (CaptainToolsQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
