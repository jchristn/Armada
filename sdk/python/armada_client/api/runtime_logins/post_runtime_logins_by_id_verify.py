from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login import RuntimeLogin


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runtime-logins/{id}/verify".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLogin:
    if response.status_code == 200:
        response_200 = RuntimeLogin.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RuntimeLogin:
    """Verify a runtime login

     Probe the login on its host now and record the observed status, account and expiry. 503 when this
    Admiral has no host-side login operations.

    Args:
        id (str): Runtime login ID (rlg_ prefix)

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
) -> RuntimeLogin:
    """Verify a runtime login

     Probe the login on its host now and record the observed status, account and expiry. 503 when this
    Admiral has no host-side login operations.

    Args:
        id (str): Runtime login ID (rlg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
