from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login_sign_in import RuntimeLoginSignIn


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/runtime-logins/{id}/sign-in".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLoginSignIn:
    if response.status_code == 200:
        response_200 = RuntimeLoginSignIn.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RuntimeLoginSignIn:
    """Get sign-in commands for a runtime login

     The exact command to sign this login in on its host, per shell (POSIX and PowerShell), with notes.
    Armada never runs it; the operator does, then verifies. 503 when this Admiral has no host-side login
    operations.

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
) -> RuntimeLoginSignIn:
    """Get sign-in commands for a runtime login

     The exact command to sign this login in on its host, per shell (POSIX and PowerShell), with notes.
    Armada never runs it; the operator does, then verifies. 503 when this Admiral has no host-side login
    operations.

    Args:
        id (str): Runtime login ID (rlg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
