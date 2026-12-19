from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.a2a_peer import A2APeer


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/a2a/peers/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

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
) -> A2APeer:
    """Remove a peer

     Removes a peer: its credential stops working at once. The row stays, in state Removed, for the audit
    trail of the tasks it sent.

    Args:
        id (str): Peer ID (apr_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> A2APeer:
    """Remove a peer

     Removes a peer: its credential stops working at once. The row stays, in state Removed, for the audit
    trail of the tasks it sent.

    Args:
        id (str): Peer ID (apr_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
