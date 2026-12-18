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
        "method": "post",
        "url": "/api/v1/remote-employees/{id}/refresh".format(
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
    """Refresh a remote employee's Agent Card

     Fetches the card now. An unchanged card only moves the next refresh; a changed one is kept aside,
    the employee is CardChanged and takes no work, and a person accepts the change.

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
    """Refresh a remote employee's Agent Card

     Fetches the card now. An unchanged card only moves the next refresh; a changed one is kept aside,
    the employee is CardChanged and takes no work, and a person accepts the change.

    Args:
        id (str): Employee ID (emp_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
