from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.trigger import Trigger


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/triggers/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Trigger:
    if response.status_code == 200:
        response_200 = Trigger.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Trigger:
    """Get a trigger

     A trigger by id (trg_) or name. HasSigningSecret says whether it has one; the value is never
    returned here.

    Args:
        id (str): Trigger ID (trg_ prefix) or name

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
) -> Trigger:
    """Get a trigger

     A trigger by id (trg_) or name. HasSigningSecret says whether it has one; the value is never
    returned here.

    Args:
        id (str): Trigger ID (trg_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
