from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.a2a_peer import A2APeer
from ...models.a2a_peer_request import A2APeerRequest


def _get_kwargs(
    id: str,
    *,
    body: A2APeerRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/a2a/peers/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> A2APeer:
    if response.status_code == 200:
        response_200 = A2APeer.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: A2APeerRequest,
) -> A2APeer:
    """Change a peer

     Changes a peer's name, description, scope, rates or state (Active or Suspended); a field left out
    keeps its value. Widening a peer is a person's act, so this route is one.

    Args:
        id (str): Peer ID (apr_ prefix)
        body (A2APeerRequest):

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
    body: A2APeerRequest,
) -> A2APeer:
    """Change a peer

     Changes a peer's name, description, scope, rates or state (Active or Suspended); a field left out
    keeps its value. Widening a peer is a person's act, so this route is one.

    Args:
        id (str): Peer ID (apr_ prefix)
        body (A2APeerRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
