from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.secret_grant import SecretGrant


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/secret-grants/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> SecretGrant:
    if response.status_code == 200:
        response_200 = SecretGrant.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> SecretGrant:
    """Revoke a secret grant

     Tenant admins. The grant ends, and so does every grant passed down from it. A run that has the value
    keeps it until it ends. The record stays.

    Args:
        id (str): Grant ID (sgr_ prefix)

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
) -> SecretGrant:
    """Revoke a secret grant

     Tenant admins. The grant ends, and so does every grant passed down from it. A run that has the value
    keeps it until it ends. The record stays.

    Args:
        id (str): Grant ID (sgr_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
