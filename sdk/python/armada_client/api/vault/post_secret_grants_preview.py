from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.secret_grant_preview import SecretGrantPreview
from ...models.secret_grant_request import SecretGrantRequest


def _get_kwargs(
    *,
    body: SecretGrantRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/secret-grants/preview",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> SecretGrantPreview:
    if response.status_code == 200:
        response_200 = SecretGrantPreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: SecretGrantRequest,
) -> SecretGrantPreview:
    """Preview a secret grant

     Stores nothing. Lists the open missions that would receive the value and, for the others of the
    employee, why not; states the containment level and warns when captains of other employees run any
    command where the value is used. A grant that would be refused says why in Refusal.

    Args:
        body (SecretGrantRequest):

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
    body: SecretGrantRequest,
) -> SecretGrantPreview:
    """Preview a secret grant

     Stores nothing. Lists the open missions that would receive the value and, for the others of the
    employee, why not; states the containment level and warns when captains of other employees run any
    command where the value is used. A grant that would be refused says why in Refusal.

    Args:
        body (SecretGrantRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
