from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_timeline_page import BlackBoxTimelinePage
from ...models.enumeration_query import EnumerationQuery
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/{id}/timeline/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxTimelinePage:
    if response.status_code == 200:
        response_200 = BlackBoxTimelinePage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> BlackBoxTimelinePage:
    """Enumerate an entry's combined timeline

     POST form of GET /api/v1/blackbox/{id}/timeline: order and paging come from the body (oldest first
    when order is not given), and querystring values override them.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        body (EnumerationQuery | Unset):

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
    body: EnumerationQuery | Unset = UNSET,
) -> BlackBoxTimelinePage:
    """Enumerate an entry's combined timeline

     POST form of GET /api/v1/blackbox/{id}/timeline: order and paging come from the body (oldest first
    when order is not given), and querystring values override them.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
