from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.remote_employee import RemoteEmployee


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/remote-employees/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RemoteEmployee:
    if response.status_code == 200:
        response_200 = RemoteEmployee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RemoteEmployee:
    """Get a remote employee

     The employee, its agent (protocol, endpoint, state, the card Armada uses) and, when a refreshed card
    waits to be accepted, its changes as a list.

    Args:
        id (str): Employee ID (emp_ prefix) or name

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
) -> RemoteEmployee:
    """Get a remote employee

     The employee, its agent (protocol, endpoint, state, the card Armada uses) and, when a refreshed card
    waits to be accepted, its changes as a list.

    Args:
        id (str): Employee ID (emp_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
