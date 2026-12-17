from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.password_change_request import PasswordChangeRequest
from ...models.who_am_i_result import WhoAmIResult


def _get_kwargs(
    *,
    body: PasswordChangeRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/account/password",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> WhoAmIResult:
    if response.status_code == 200:
        response_200 = WhoAmIResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PasswordChangeRequest,
) -> WhoAmIResult:
    """Change the caller's password

     Changes the authenticated user's password after verifying the current one. Required before a
    dashboard session for the seeded admin@armada account (default password) can use the rest of the
    API. Changing the default admin's password also deactivates the seeded "default" bearer token.

    Args:
        body (PasswordChangeRequest):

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
    body: PasswordChangeRequest,
) -> WhoAmIResult:
    """Change the caller's password

     Changes the authenticated user's password after verifying the current one. Required before a
    dashboard session for the seeded admin@armada account (default password) can use the rest of the
    API. Changing the default admin's password also deactivates the seeded "default" bearer token.

    Args:
        body (PasswordChangeRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
