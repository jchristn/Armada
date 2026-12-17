from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.armada_event import ArmadaEvent


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/events/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ArmadaEvent:
    if response.status_code == 200:
        response_200 = ArmadaEvent.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ArmadaEvent:
    """Get an event

     Returns one event by ID, scoped like the event list (global admins see every event, tenant admins
    their tenant's, users their own).

    Args:
        id (str): Event ID (evt_ prefix)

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
) -> ArmadaEvent:
    """Get an event

     Returns one event by ID, scoped like the event list (global admins see every event, tenant admins
    their tenant's, users their own).

    Args:
        id (str): Event ID (evt_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
