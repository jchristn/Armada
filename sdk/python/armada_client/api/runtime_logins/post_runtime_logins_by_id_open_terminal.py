from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login_terminal_result import RuntimeLoginTerminalResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runtime-logins/{id}/open-terminal".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLoginTerminalResult:
    if response.status_code == 200:
        response_200 = RuntimeLoginTerminalResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RuntimeLoginTerminalResult:
    """Open a sign-in terminal for a runtime login

     Open a terminal on the login's host desktop that runs its sign-in command (creating the login's
    directory owner-only when missing); the operator finishes the sign-in there, then verifies. Only
    when the sign-in guidance reports CanOpenTerminal: the login's Harbor advertises the runtime-login-
    terminal capability, or, for an Admiral-host login, RuntimeLogins.AdmiralOpensSignInTerminal is true
    and the Admiral runs in a desktop session. 200 with Opened false and Message when the host tried and
    no terminal started (Command is the command to run by hand); 409 (Data.Code
    RuntimeLoginUnsupportedOnHost) when the host cannot open terminals; 400 for an API-key login, which
    needs no sign-in; 409 when its Harbor is not connected; 503 when this Admiral has no host-side login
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
) -> RuntimeLoginTerminalResult:
    """Open a sign-in terminal for a runtime login

     Open a terminal on the login's host desktop that runs its sign-in command (creating the login's
    directory owner-only when missing); the operator finishes the sign-in there, then verifies. Only
    when the sign-in guidance reports CanOpenTerminal: the login's Harbor advertises the runtime-login-
    terminal capability, or, for an Admiral-host login, RuntimeLogins.AdmiralOpensSignInTerminal is true
    and the Admiral runs in a desktop session. 200 with Opened false and Message when the host tried and
    no terminal started (Command is the command to run by hand); 409 (Data.Code
    RuntimeLoginUnsupportedOnHost) when the host cannot open terminals; 400 for an API-key login, which
    needs no sign-in; 409 when its Harbor is not connected; 503 when this Admiral has no host-side login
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
