from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.secret import Secret


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/secrets/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Secret:
    if response.status_code == 200:
        response_200 = Secret.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Secret:
    """Get a secret

     A secret by id (sec_) or name, without its value. Location says where the value is. ValueChanges is
    who wrote it and when, newest first, at most 100. An admin also gets RevealScopes, the personal
    tokens that may reveal it.

    Args:
        id (str): Secret ID (sec_ prefix) or name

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
) -> Secret:
    """Get a secret

     A secret by id (sec_) or name, without its value. Location says where the value is. ValueChanges is
    who wrote it and when, newest first, at most 100. An admin also gets RevealScopes, the personal
    tokens that may reveal it.

    Args:
        id (str): Secret ID (sec_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
