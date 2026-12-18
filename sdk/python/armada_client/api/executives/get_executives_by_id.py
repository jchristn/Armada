from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/executives/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Employee:
    if response.status_code == 200:
        response_200 = Employee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Employee:
    """Get an executive

     Returns one executive the caller may talk to, or any of the tenant for an admin. OwnerUserId is the
    person it answers to. The built-in executive has none until an admin names one: until then everyone
    in the tenant may talk to it, and its notices go to the tenant admins.

    Args:
        id (str): Executive ID (emp_ prefix)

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
) -> Employee:
    """Get an executive

     Returns one executive the caller may talk to, or any of the tenant for an admin. OwnerUserId is the
    person it answers to. The built-in executive has none until an admin names one: until then everyone
    in the tenant may talk to it, and its notices go to the tenant admins.

    Args:
        id (str): Executive ID (emp_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
