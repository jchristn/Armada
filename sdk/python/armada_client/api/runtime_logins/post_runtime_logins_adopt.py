from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login import RuntimeLogin
from ...models.runtime_login_adopt_request import RuntimeLoginAdoptRequest


def _get_kwargs(
    *,
    body: RuntimeLoginAdoptRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runtime-logins/adopt",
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
    body: RuntimeLoginAdoptRequest,
) -> RuntimeLogin:
    """Adopt a discovered runtime login

     Track a login found by discover and verify it. The source directory is used in place, never moved.

    Args:
        body (RuntimeLoginAdoptRequest):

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
    body: RuntimeLoginAdoptRequest,
) -> RuntimeLogin:
    """Adopt a discovered runtime login

     Track a login found by discover and verify it. The source directory is used in place, never moved.

    Args:
        body (RuntimeLoginAdoptRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
