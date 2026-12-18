from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.credential import Credential
from ...models.enroll_request import EnrollRequest


def _get_kwargs(
    *,
    body: EnrollRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/credentials/enroll",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Credential:
    if response.status_code == 201:
        response_201 = Credential.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnrollRequest,
) -> Credential:
    """Exchange an enrollment code

     Unauthenticated and rate-limited. Exchanges a code for its token. A code works once.

    Args:
        body (EnrollRequest):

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
    body: EnrollRequest,
) -> Credential:
    """Exchange an enrollment code

     Unauthenticated and rate-limited. Exchanges a code for its token. A code works once.

    Args:
        body (EnrollRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
