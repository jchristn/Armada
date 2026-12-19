from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.propagation import Propagation


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/propagations/{id}/settle".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Propagation:
    if response.status_code == 200:
        response_200 = Propagation.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Propagation:
    """Settle what was left

     A person says that the repositories a propagation left for them are taken care of. Their item leaves
    Needs You. No agent can call it.

    Args:
        id (str): Propagation ID (pgn_ prefix)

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
) -> Propagation:
    """Settle what was left

     A person says that the repositories a propagation left for them are taken care of. Their item leaves
    Needs You. No agent can call it.

    Args:
        id (str): Propagation ID (pgn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
