from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.password_verify_request import PasswordVerifyRequest
from ...models.password_verify_result import PasswordVerifyResult


def _get_kwargs(
    *,
    body: PasswordVerifyRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/users/verify-password",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PasswordVerifyResult:
    if response.status_code == 200:
        response_200 = PasswordVerifyResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PasswordVerifyRequest,
) -> PasswordVerifyResult:
    """Check a user's password (admin only)

     Checks a password whatever the tenant's state, for Armada.Onboarding to sign in the owner of a
    suspended tenant. Returns Valid false (200) for an unknown or inactive user or a wrong password.
    Rate-limited like sign-in.

    Args:
        body (PasswordVerifyRequest):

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
    body: PasswordVerifyRequest,
) -> PasswordVerifyResult:
    """Check a user's password (admin only)

     Checks a password whatever the tenant's state, for Armada.Onboarding to sign in the owner of a
    suspended tenant. Returns Valid false (200) for an unknown or inactive user or a wrong password.
    Rate-limited like sign-in.

    Args:
        body (PasswordVerifyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
