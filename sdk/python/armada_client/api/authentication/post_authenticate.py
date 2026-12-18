from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.authenticate_request import AuthenticateRequest
from ...models.authenticate_result import AuthenticateResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: AuthenticateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/authenticate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AuthenticateResult:
    if response.status_code == 200:
        response_200 = AuthenticateResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: AuthenticateRequest | Unset = UNSET,
) -> AuthenticateResult:
    """Sign in

     Opens a session with an email and password, or with a one-time sign-in code, and returns its token.
    Client says which client signs in, and ElevationSecret (at least 32 characters) registers a secret
    the client can elevate the session with later. Without a body it checks the credential of the
    request's headers and returns the same token.

    Args:
        body (AuthenticateRequest | Unset):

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
    body: AuthenticateRequest | Unset = UNSET,
) -> AuthenticateResult:
    """Sign in

     Opens a session with an email and password, or with a one-time sign-in code, and returns its token.
    Client says which client signs in, and ElevationSecret (at least 32 characters) registers a secret
    the client can elevate the session with later. Without a body it checks the credential of the
    request's headers and returns the same token.

    Args:
        body (AuthenticateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
