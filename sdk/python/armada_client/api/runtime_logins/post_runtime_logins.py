from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login import RuntimeLogin
from ...models.runtime_login_request import RuntimeLoginRequest


def _get_kwargs(
    *,
    body: RuntimeLoginRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runtime-logins",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLogin:
    if response.status_code == 201:
        response_201 = RuntimeLogin.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RuntimeLoginRequest,
) -> RuntimeLogin:
    """Create a runtime login

     Create a login for one harness on one host (the Admiral, or a Harbor in the caller's tenant). Mode
    HostDefault uses the CLI's default location, ConfigDirectory a directory of its own (a managed one
    under RuntimeLogins.ManagedRoot when ConfigDirectory is omitted), ApiKey a key sent once in the
    write-only apiKey field. The login starts Unverified; verify it after signing in. Names are unique
    per tenant, host and runtime (409).

    Args:
        body (RuntimeLoginRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: RuntimeLoginRequest,
) -> RuntimeLogin:
    """Create a runtime login

     Create a login for one harness on one host (the Admiral, or a Harbor in the caller's tenant). Mode
    HostDefault uses the CLI's default location, ConfigDirectory a directory of its own (a managed one
    under RuntimeLogins.ManagedRoot when ConfigDirectory is omitted), ApiKey a key sent once in the
    write-only apiKey field. The login starts Unverified; verify it after signing in. Names are unique
    per tenant, host and runtime (409).

    Args:
        body (RuntimeLoginRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
