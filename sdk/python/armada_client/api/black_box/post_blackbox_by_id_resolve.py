from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_entry import BlackBoxEntry
from ...models.black_box_resolve_request import BlackBoxResolveRequest


def _get_kwargs(
    id: str,
    *,
    body: BlackBoxResolveRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/{id}/resolve".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxEntry:
    if response.status_code == 200:
        response_200 = BlackBoxEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: BlackBoxResolveRequest,
) -> BlackBoxEntry:
    """Resolve a black box entry

     Sets the resolution (Open, Resolved, Duplicate, WontFix or ArmadaFixed), an optional note (up to
    2000 characters) and link (up to 1000), recomputes the expiry and emits blackbox.resolved. Open
    clears ResolvedUtc.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        body (BlackBoxResolveRequest):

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
    body: BlackBoxResolveRequest,
) -> BlackBoxEntry:
    """Resolve a black box entry

     Sets the resolution (Open, Resolved, Duplicate, WontFix or ArmadaFixed), an optional note (up to
    2000 characters) and link (up to 1000), recomputes the expiry and emits blackbox.resolved. Open
    clears ResolvedUtc.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        body (BlackBoxResolveRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
